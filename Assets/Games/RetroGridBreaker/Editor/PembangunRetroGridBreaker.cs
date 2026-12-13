#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using RetroGridBreaker.Inti;
using RetroGridBreaker.Permainan;
using RetroGridBreaker.Antarmuka;

namespace RetroGridBreaker.AlatEditor
{
    /// <summary>
    /// Pembangun otomatis seluruh aset gambar Retro 70-an, suara prosedural (.wav), bahan fisika pantul,
    /// konfigurasi Tingkat 1 sampai 3, cetakan objek (prefab), adegan MenuUtama dan Permainan, serta daftar bangun.
    /// Aman dijalankan berulang kali tanpa menimbulkan duplikasi aset atau objek.
    /// </summary>
    public static class PembangunRetroGridBreaker
    {
        private const string FolderGambar = "Assets/Games/RetroGridBreaker/Sprites";
        private const string FolderMaterial = "Assets/Games/RetroGridBreaker/Materials";
        private const string FolderSuara = "Assets/Games/RetroGridBreaker/Audio";
        private const string FolderTingkat = "Assets/Games/RetroGridBreaker/Levels";
        private const string FolderCetakan = "Assets/Games/RetroGridBreaker/Prefabs";
        private const string FolderAdegan = "Assets/Games/RetroGridBreaker/Scenes";

        private const string JalurBahanPantul = "Assets/Games/RetroGridBreaker/Materials/BahanPantulBola.physicsMaterial2D";
        private const string JalurAdeganUtama = "Assets/Games/RetroGridBreaker/Scenes/Scene_RetroGridBreaker.unity";

        // Palet Warna Retro 70-an
        private static readonly Color WarnaUnguLatar    = UbahHex("#312938");
        private static readonly Color WarnaUnguGelap    = UbahHex("#231D29");
        private static readonly Color WarnaBingkai      = UbahHex("#463A52");
        private static readonly Color WarnaHijauSage    = UbahHex("#89A194");
        private static readonly Color WarnaKrem         = UbahHex("#CFC89A");
        private static readonly Color WarnaOker         = UbahHex("#CB883A");
        private static readonly Color WarnaTerracotta   = UbahHex("#A14016");

        /// <summary>
        /// Versi otomatis tanpa dialog untuk eksekusi batchmode Unity.
        /// </summary>
        public static void BuatSemuaAsetDanAdeganBatch()
        {
            PastikanSemuaFolder();
            BuatSemuaGambar();
            PhysicsMaterial2D bahanPantul = BuatAtauPerbaruiBahanPantul();
            BuatSemuaSuara();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuatAtauPerbaruiTingkat();
            AssetDatabase.SaveAssets();
            KumpulanCetakan cetakan = BuatAtauPerbaruiCetakan(bahanPantul);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            HapusAdeganLamaJikaAda();
            BangunAdeganUtama(cetakan, bahanPantul);
            AturDaftarBangunAdegan();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            List<string> masalah = new List<string>();
            PeriksaHasilProyek(masalah);
            if (masalah.Count > 0)
            {
                Debug.LogError("[PembangunRetroGridBreaker] BATCH MASALAH:\n- " + string.Join("\n- ", masalah));
            }
            else
            {
                Debug.Log("[PembangunRetroGridBreaker] BATCH BERHASIL: Scene_RetroGridBreaker.unity & semua aset selesai dibangun ulang.");
            }
        }

        [MenuItem("Alat/Retro Grid Breaker/Buat Aset dan Adegan")]
        public static void BuatSemuaAsetDanAdegan()
        {
            List<string> daftarMasalah = new List<string>();

            try
            {
                EditorUtility.DisplayProgressBar("Retro Grid Breaker", "Menyiapkan folder proyek...", 0.05f);
                PastikanSemuaFolder();

                EditorUtility.DisplayProgressBar("Retro Grid Breaker", "Membuat gambar Retro 70-an tajam...", 0.15f);
                BuatSemuaGambar();

                EditorUtility.DisplayProgressBar("Retro Grid Breaker", "Membuat bahan fisika pantulan bola...", 0.28f);
                PhysicsMaterial2D bahanPantul = BuatAtauPerbaruiBahanPantul();

                EditorUtility.DisplayProgressBar("Retro Grid Breaker", "Membuat klip suara retro prosedural (.wav)...", 0.40f);
                BuatSemuaSuara();

                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                EditorUtility.DisplayProgressBar("Retro Grid Breaker", "Membuat konfigurasi Tingkat 1 - 3...", 0.55f);
                BuatAtauPerbaruiTingkat();
                AssetDatabase.SaveAssets();

                EditorUtility.DisplayProgressBar("Retro Grid Breaker", "Membuat dan menghubungkan cetakan objek...", 0.70f);
                KumpulanCetakan cetakan = BuatAtauPerbaruiCetakan(bahanPantul);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                EditorUtility.DisplayProgressBar("Retro Grid Breaker", "Membangun adegan tunggal PermainanUtama (16:9)...", 0.85f);
                HapusAdeganLamaJikaAda();
                BangunAdeganUtama(cetakan, bahanPantul);

                EditorUtility.DisplayProgressBar("Retro Grid Breaker", "Mendaftarkan urutan adegan & pemeriksaan akhir...", 0.95f);
                AturDaftarBangunAdegan();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                PeriksaHasilProyek(daftarMasalah);
            }
            catch (Exception galat)
            {
                daftarMasalah.Add($"Kesalahan tidak terduga: {galat.Message}");
                Debug.LogException(galat);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            if (daftarMasalah.Count == 0)
            {
                Debug.Log("[PembangunRetroGridBreaker] BERHASIL: Seluruh gambar, suara, tingkat 1-3, cetakan, adegan tunggal (PermainanUtama), dan daftar bangun selesai dibuat dan lolos pemeriksaan.");
                EditorUtility.DisplayDialog(
                    "Retro Grid Breaker - Selesai",
                    "Seluruh aset gambar, material fisika, suara retro, Tingkat 1-3, Prefab, serta adegan Scene_RetroGridBreaker.unity berhasil dibuat dan lolos pemeriksaan!\n\nBuka Assets/Games/RetroGridBreaker/Scenes/Scene_RetroGridBreaker.unity lalu tekan tombol Putar untuk langsung bermain.",
                    "Baik"
                );
            }
            else
            {
                string laporan = string.Join("\n- ", daftarMasalah);
                Debug.LogError($"[PembangunRetroGridBreaker] Ditemukan {daftarMasalah.Count} masalah:\n- {laporan}");
                EditorUtility.DisplayDialog(
                    "Retro Grid Breaker - Peringatan Pemeriksaan",
                    $"Pembangun selesai tetapi menemukan {daftarMasalah.Count} masalah:\n\n- {laporan}\n\nLihat jendela Konsol untuk rincian lengkap.",
                    "Tutup"
                );
            }
        }

        // ==================== 1. FOLDER PROYEK ====================

        private static void PastikanSemuaFolder()
        {
            string[] daftarFolder = { FolderGambar, FolderMaterial, FolderSuara, FolderTingkat, FolderCetakan, FolderAdegan };
            foreach (string folder in daftarFolder)
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }
            AssetDatabase.Refresh();
        }

        // ==================== 2. PEMBUATAN GAMBAR 2D TAJAM (FilterMode.Point) ====================

        private static void BuatSemuaGambar()
        {
            SimpanGambarBalok($"{FolderGambar}/Balok_Biasa.png", WarnaHijauSage, UbahKecerahan(WarnaHijauSage, 1.18f), UbahKecerahan(WarnaHijauSage, 0.72f), 0);
            SimpanGambarBalok($"{FolderGambar}/Balok_BolaKembarTiga.png", WarnaOker, UbahKecerahan(WarnaOker, 1.18f), UbahKecerahan(WarnaOker, 0.70f), 1);
            SimpanGambarBalok($"{FolderGambar}/Balok_PelindungBawah.png", WarnaTerracotta, UbahKecerahan(WarnaTerracotta, 1.22f), UbahKecerahan(WarnaTerracotta, 0.68f), 2);
            SimpanGambarBalok($"{FolderGambar}/Balok_Bonus.png", WarnaKrem, UbahKecerahan(WarnaKrem, 1.12f), UbahKecerahan(WarnaKrem, 0.72f), 3);

            SimpanGambarPemukul($"{FolderGambar}/Pemukul.png");
            SimpanGambarBola($"{FolderGambar}/Bola.png");
            SimpanGambarPenguat($"{FolderGambar}/Penguat_BolaKembarTiga.png", WarnaOker, true);
            SimpanGambarPenguat($"{FolderGambar}/Penguat_PelindungBawah.png", WarnaTerracotta, false);
            SimpanGambarPelindungBawah($"{FolderGambar}/PelindungBawah.png");
            SimpanGambarDinding($"{FolderGambar}/DindingArena.png");
            SimpanGambarKotakAntarmuka($"{FolderGambar}/Panel_Antarmuka.png", WarnaUnguGelap, WarnaOker, 4);
            SimpanGambarKotakAntarmuka($"{FolderGambar}/Tombol_Antarmuka.png", WarnaOker, WarnaKrem, 3);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string[] jalurGambar =
            {
                $"{FolderGambar}/Balok_Biasa.png",
                $"{FolderGambar}/Balok_BolaKembarTiga.png",
                $"{FolderGambar}/Balok_PelindungBawah.png",
                $"{FolderGambar}/Balok_Bonus.png",
                $"{FolderGambar}/Pemukul.png",
                $"{FolderGambar}/Bola.png",
                $"{FolderGambar}/Penguat_BolaKembarTiga.png",
                $"{FolderGambar}/Penguat_PelindungBawah.png",
                $"{FolderGambar}/PelindungBawah.png",
                $"{FolderGambar}/DindingArena.png",
                $"{FolderGambar}/Panel_Antarmuka.png",
                $"{FolderGambar}/Tombol_Antarmuka.png"
            };

            foreach (string jalur in jalurGambar)
            {
                AturImporGambarTajam(jalur);
            }
        }

        private static void AturImporGambarTajam(string jalurAset)
        {
            TextureImporter pengimpor = AssetImporter.GetAtPath(jalurAset) as TextureImporter;
            if (pengimpor == null)
            {
                return;
            }

            pengimpor.textureType = TextureImporterType.Sprite;
            pengimpor.spriteImportMode = SpriteImportMode.Single;
            pengimpor.spritePixelsPerUnit = 64f;
            pengimpor.filterMode = FilterMode.Point;
            pengimpor.textureCompression = TextureImporterCompression.Uncompressed;
            pengimpor.mipmapEnabled = false;
            pengimpor.alphaIsTransparency = true;
            pengimpor.SaveAndReimport();
        }

        private static void SimpanGambarBalok(string jalur, Color warnaDasar, Color warnaTerang, Color warnaGelap, int modeIkon)
        {
            const int lebar = 64;
            const int tinggi = 32;
            Texture2D tekstur = new Texture2D(lebar, tinggi, TextureFormat.RGBA32, false);

            for (int y = 0; y < tinggi; y++)
            {
                for (int x = 0; x < lebar; x++)
                {
                    Color warna = warnaDasar;
                    bool tepiLuar = x < 2 || x >= lebar - 2 || y < 2 || y >= tinggi - 2;
                    bool sisiTerang = (x >= 2 && x < 5 && y >= 2 && y < tinggi - 2) || (y >= tinggi - 5 && y < tinggi - 2 && x >= 2 && x < lebar - 2);
                    bool sisiGelap = (x >= lebar - 5 && x < lebar - 2 && y >= 2 && y < tinggi - 2) || (y >= 2 && y < 5 && x >= 2 && x < lebar - 2);

                    if (tepiLuar) warna = WarnaUnguGelap;
                    else if (sisiTerang) warna = warnaTerang;
                    else if (sisiGelap) warna = warnaGelap;
                    else if ((x + y) % 8 == 0 && modeIkon == 0) warna = UbahKecerahan(warnaDasar, 0.94f);

                    tekstur.SetPixel(x, y, warna);
                }
            }

            if (modeIkon == 1) // Bola Kembar Tiga: 3 kotak krem
            {
                GambarKotak(tekstur, 18, 12, 6, 8, WarnaKrem);
                GambarKotak(tekstur, 29, 12, 6, 8, WarnaKrem);
                GambarKotak(tekstur, 40, 12, 6, 8, WarnaKrem);
            }
            else if (modeIkon == 2) // Pelindung Bawah: garis pelindung krem
            {
                GambarKotak(tekstur, 12, 13, 40, 6, WarnaKrem);
                GambarKotak(tekstur, 16, 15, 32, 2, WarnaOker);
            }
            else if (modeIkon == 3) // Bonus: bentuk wajik
            {
                int pusatX = lebar / 2;
                int pusatY = tinggi / 2;
                for (int dy = -6; dy <= 6; dy++)
                {
                    int bentang = 6 - Mathf.Abs(dy);
                    for (int dx = -bentang; dx <= bentang; dx++)
                    {
                        tekstur.SetPixel(pusatX + dx, pusatY + dy, WarnaTerracotta);
                    }
                }
            }

            TulisTeksturPng(tekstur, jalur);
        }

        private static void SimpanGambarPemukul(string jalur)
        {
            const int lebar = 128;
            const int tinggi = 24;
            Texture2D tekstur = new Texture2D(lebar, tinggi, TextureFormat.RGBA32, false);

            for (int y = 0; y < tinggi; y++)
            {
                for (int x = 0; x < lebar; x++)
                {
                    Color warna = WarnaOker;
                    if (x < 2 || x >= lebar - 2 || y < 2 || y >= tinggi - 2) warna = WarnaUnguGelap;
                    else if (x < 14 || x >= lebar - 14) warna = WarnaKrem;
                    else if (y >= tinggi - 6) warna = UbahKecerahan(WarnaOker, 1.18f);
                    else if (y < 6) warna = UbahKecerahan(WarnaOker, 0.72f);
                    else if (x >= 56 && x < 72 && y >= 7 && y < tinggi - 7) warna = WarnaTerracotta;

                    tekstur.SetPixel(x, y, warna);
                }
            }

            TulisTeksturPng(tekstur, jalur);
        }

        private static void SimpanGambarBola(string jalur)
        {
            const int ukuran = 24;
            Texture2D tekstur = new Texture2D(ukuran, ukuran, TextureFormat.RGBA32, false);
            float jariJari = (ukuran * 0.5f) - 1.5f;
            float pusat = (ukuran - 1) * 0.5f;

            for (int y = 0; y < ukuran; y++)
            {
                for (int x = 0; x < ukuran; x++)
                {
                    float dx = x - pusat;
                    float dy = y - pusat;
                    float jarak = Mathf.Sqrt(dx * dx + dy * dy);

                    if (jarak > jariJari) tekstur.SetPixel(x, y, Color.clear);
                    else if (jarak > jariJari - 1.6f) tekstur.SetPixel(x, y, WarnaUnguGelap);
                    else if (dx < -1.5f && dy > 1.5f && jarak < jariJari - 3.5f) tekstur.SetPixel(x, y, UbahKecerahan(WarnaKrem, 1.15f));
                    else tekstur.SetPixel(x, y, WarnaKrem);
                }
            }

            TulisTeksturPng(tekstur, jalur);
        }

        private static void SimpanGambarPenguat(string jalur, Color warnaBadan, bool adalahBolaKembarTiga)
        {
            const int lebar = 36;
            const int tinggi = 24;
            Texture2D tekstur = new Texture2D(lebar, tinggi, TextureFormat.RGBA32, false);

            for (int y = 0; y < tinggi; y++)
            {
                for (int x = 0; x < lebar; x++)
                {
                    bool sudut = (x < 2 || x >= lebar - 2) && (y < 2 || y >= tinggi - 2);
                    if (sudut) tekstur.SetPixel(x, y, Color.clear);
                    else if (x < 2 || x >= lebar - 2 || y < 2 || y >= tinggi - 2) tekstur.SetPixel(x, y, WarnaKrem);
                    else tekstur.SetPixel(x, y, warnaBadan);
                }
            }

            if (adalahBolaKembarTiga)
            {
                GambarKotak(tekstur, 7, 9, 5, 6, WarnaKrem);
                GambarKotak(tekstur, 15, 9, 5, 6, WarnaKrem);
                GambarKotak(tekstur, 23, 9, 5, 6, WarnaKrem);
            }
            else
            {
                GambarKotak(tekstur, 6, 10, 24, 4, WarnaKrem);
            }

            TulisTeksturPng(tekstur, jalur);
        }

        private static void SimpanGambarPelindungBawah(string jalur)
        {
            const int lebar = 128;
            const int tinggi = 16;
            Texture2D tekstur = new Texture2D(lebar, tinggi, TextureFormat.RGBA32, false);

            for (int y = 0; y < tinggi; y++)
            {
                for (int x = 0; x < lebar; x++)
                {
                    Color warna = WarnaTerracotta;
                    if (y < 2 || y >= tinggi - 2) warna = WarnaKrem;
                    else if (y >= 5 && y < 11) warna = ((x / 8) % 2 == 0) ? WarnaOker : WarnaTerracotta;
                    tekstur.SetPixel(x, y, warna);
                }
            }

            TulisTeksturPng(tekstur, jalur);
        }

        private static void SimpanGambarDinding(string jalur)
        {
            const int ukuran = 64;
            Texture2D tekstur = new Texture2D(ukuran, ukuran, TextureFormat.RGBA32, false);

            for (int y = 0; y < ukuran; y++)
            {
                for (int x = 0; x < ukuran; x++)
                {
                    Color warna = WarnaBingkai;
                    if (x < 2 || x >= ukuran - 2 || y < 2 || y >= ukuran - 2) warna = WarnaOker;
                    else if ((x % 16 == 0) || (y % 16 == 0)) warna = UbahKecerahan(WarnaBingkai, 0.85f);
                    tekstur.SetPixel(x, y, warna);
                }
            }

            TulisTeksturPng(tekstur, jalur);
        }

        private static void SimpanGambarKotakAntarmuka(string jalur, Color warnaIsi, Color warnaGaris, int tebalGaris)
        {
            const int ukuran = 32;
            Texture2D tekstur = new Texture2D(ukuran, ukuran, TextureFormat.RGBA32, false);

            for (int y = 0; y < ukuran; y++)
            {
                for (int x = 0; x < ukuran; x++)
                {
                    bool adalahGaris = x < tebalGaris || x >= ukuran - tebalGaris || y < tebalGaris || y >= ukuran - tebalGaris;
                    tekstur.SetPixel(x, y, adalahGaris ? warnaGaris : warnaIsi);
                }
            }

            TulisTeksturPng(tekstur, jalur);
        }

        private static void GambarKotak(Texture2D tekstur, int x0, int y0, int lebar, int tinggi, Color warna)
        {
            for (int y = y0; y < y0 + tinggi && y < tekstur.height; y++)
            {
                for (int x = x0; x < x0 + lebar && x < tekstur.width; x++)
                {
                    if (x >= 0 && y >= 0) tekstur.SetPixel(x, y, warna);
                }
            }
        }

        private static void TulisTeksturPng(Texture2D tekstur, string jalurAset)
        {
            tekstur.Apply();
            byte[] dataPng = tekstur.EncodeToPNG();
            File.WriteAllBytes(jalurAset, dataPng);
            UnityEngine.Object.DestroyImmediate(tekstur);
        }

        // ==================== 3. BAHAN FISIKA PANTULAN ====================

        private static PhysicsMaterial2D BuatAtauPerbaruiBahanPantul()
        {
            PhysicsMaterial2D bahan = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(JalurBahanPantul);
            if (bahan == null)
            {
                bahan = new PhysicsMaterial2D("BahanPantulBola");
                AssetDatabase.CreateAsset(bahan, JalurBahanPantul);
            }

            bahan.friction = 0f;
            bahan.bounciness = 1f;
            EditorUtility.SetDirty(bahan);
            return bahan;
        }

        // ==================== 4. PEMBUATAN SUARA RETRO PROSEDURAL (.WAV) ====================

        private static void BuatSemuaSuara()
        {
            TulisWav($"{FolderSuara}/Efek_PantulPemukul.wav", BuatNada(440f, 580f, 0.08f, 0.45f, true));
            TulisWav($"{FolderSuara}/Efek_PantulDinding.wav", BuatNada(280f, 220f, 0.06f, 0.35f, true));
            TulisWav($"{FolderSuara}/Efek_BalokHancur.wav", BuatNada(520f, 760f, 0.11f, 0.45f, true));
            TulisWav($"{FolderSuara}/Efek_BalokBonus.wav", BuatRangkaianNada(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.055f, 0.45f));
            TulisWav($"{FolderSuara}/Efek_AmbilPenguat.wav", BuatRangkaianNada(new[] { 440f, 554.37f, 659.25f, 880f }, 0.06f, 0.45f));
            TulisWav($"{FolderSuara}/Efek_BolaKembarTiga.wav", BuatRangkaianNada(new[] { 392f, 523.25f, 659.25f, 783.99f, 1046.5f }, 0.05f, 0.45f));
            TulisWav($"{FolderSuara}/Efek_AktifPelindung.wav", BuatNada(260f, 620f, 0.24f, 0.45f, false));
            TulisWav($"{FolderSuara}/Efek_PantulPelindung.wav", BuatNada(340f, 520f, 0.10f, 0.42f, false));
            TulisWav($"{FolderSuara}/Efek_KehilanganNyawa.wav", BuatRangkaianNada(new[] { 392f, 329.63f, 261.63f, 196f }, 0.11f, 0.45f));
            TulisWav($"{FolderSuara}/Efek_MenangTingkat.wav", BuatRangkaianNada(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f }, 0.09f, 0.45f));
            TulisWav($"{FolderSuara}/Efek_PermainanBerakhir.wav", BuatRangkaianNada(new[] { 329.63f, 293.66f, 261.63f, 220f, 164.81f }, 0.15f, 0.45f));
            TulisWav($"{FolderSuara}/Efek_KlikTombol.wav", BuatNada(680f, 880f, 0.045f, 0.35f, true));

            TulisWav($"{FolderSuara}/Musik_MenuUtama.wav", BuatMusikLatarBerulang(
                new[] { 220f, 261.63f, 329.63f, 392f, 329.63f, 261.63f, 246.94f, 293.66f },
                new[] { 110f, 110f, 130.81f, 130.81f, 98f, 98f, 123.47f, 123.47f },
                0.35f, 0.22f
            ));

            TulisWav($"{FolderSuara}/Musik_Permainan.wav", BuatMusikLatarBerulang(
                new[] { 261.63f, 329.63f, 392f, 523.25f, 392f, 329.63f, 293.66f, 349.23f, 440f, 349.23f, 329.63f, 392f, 261.63f, 293.66f, 329.63f, 392f },
                new[] { 130.81f, 130.81f, 146.83f, 146.83f, 164.81f, 164.81f, 146.83f, 146.83f, 110f, 110f, 130.81f, 130.81f, 98f, 98f, 130.81f, 130.81f },
                0.22f, 0.20f
            ));
        }

        private static float[] BuatNada(float frekuensiAwal, float frekuensiAkhir, float durasi, float amplitudo, bool gelombangKotak)
        {
            const int lajuSampel = 22050;
            int jumlah = Mathf.Max(1, Mathf.RoundToInt(lajuSampel * durasi));
            float[] data = new float[jumlah];
            float fase = 0f;

            for (int i = 0; i < jumlah; i++)
            {
                float t = i / (float)jumlah;
                float frekuensi = Mathf.Lerp(frekuensiAwal, frekuensiAkhir, t);
                fase += (2f * Mathf.PI * frekuensi) / lajuSampel;
                float gelombang = gelombangKotak ? (Mathf.Sin(fase) >= 0f ? 1f : -1f) : Mathf.Sin(fase);
                float amplop = (1f - t) * Mathf.Min(1f, i / (lajuSampel * 0.005f));
                data[i] = gelombang * amplop * amplitudo;
            }
            return data;
        }

        private static float[] BuatRangkaianNada(float[] daftarNada, float durasiPerNada, float amplitudo)
        {
            const int lajuSampel = 22050;
            int sampelPerNada = Mathf.RoundToInt(lajuSampel * durasiPerNada);
            float[] data = new float[daftarNada.Length * sampelPerNada];

            for (int n = 0; n < daftarNada.Length; n++)
            {
                float fase = 0f;
                for (int i = 0; i < sampelPerNada; i++)
                {
                    float t = i / (float)sampelPerNada;
                    fase += (2f * Mathf.PI * daftarNada[n]) / lajuSampel;
                    float gelombang = Mathf.Sin(fase) >= 0f ? 1f : -1f;
                    float amplop = 1f - t * 0.7f;
                    data[n * sampelPerNada + i] = gelombang * amplop * amplitudo;
                }
            }
            return data;
        }

        private static float[] BuatMusikLatarBerulang(float[] melodi, float[] bas, float durasiLangkah, float amplitudo)
        {
            const int lajuSampel = 22050;
            int jumlahLangkah = melodi.Length;
            int sampelPerLangkah = Mathf.RoundToInt(lajuSampel * durasiLangkah);
            float[] data = new float[jumlahLangkah * sampelPerLangkah];
            float faseMelodi = 0f;
            float faseBas = 0f;

            for (int l = 0; l < jumlahLangkah; l++)
            {
                float frekMelodi = melodi[l];
                float frekBas = bas[l % bas.Length];

                for (int i = 0; i < sampelPerLangkah; i++)
                {
                    float t = i / (float)sampelPerLangkah;
                    faseMelodi += (2f * Mathf.PI * frekMelodi) / lajuSampel;
                    faseBas += (2f * Mathf.PI * frekBas) / lajuSampel;

                    float suaraMelodi = (Mathf.Sin(faseMelodi) >= 0f ? 0.5f : -0.5f) * (1f - t * 0.55f);
                    float suaraBas = Mathf.Sin(faseBas) * 0.65f * (1f - t * 0.3f);
                    data[l * sampelPerLangkah + i] = Mathf.Clamp((suaraMelodi + suaraBas) * amplitudo, -0.95f, 0.95f);
                }
            }
            return data;
        }

        private static void TulisWav(string jalur, float[] sampel)
        {
            const int lajuSampel = 22050;
            const short bitPerSampel = 16;
            const short kanal = 1;
            int lajuBita = lajuSampel * kanal * (bitPerSampel / 8);
            int ukuranData = sampel.Length * kanal * (bitPerSampel / 8);

            using (FileStream aliran = new FileStream(jalur, FileMode.Create, FileAccess.Write))
            using (BinaryWriter penulis = new BinaryWriter(aliran))
            {
                penulis.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                penulis.Write(36 + ukuranData);
                penulis.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                penulis.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                penulis.Write(16);
                penulis.Write((short)1);
                penulis.Write(kanal);
                penulis.Write(lajuSampel);
                penulis.Write(lajuBita);
                penulis.Write((short)(kanal * (bitPerSampel / 8)));
                penulis.Write(bitPerSampel);
                penulis.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                penulis.Write(ukuranData);

                for (int i = 0; i < sampel.Length; i++)
                {
                    short nilai = (short)Mathf.Clamp(Mathf.RoundToInt(sampel[i] * 32767f), short.MinValue, short.MaxValue);
                    penulis.Write(nilai);
                }
            }
        }

        // ==================== 5. KONFIGURASI TINGKAT 1 - 3 ====================

        private static KonfigurasiTingkat[] BuatAtauPerbaruiTingkat()
        {
            // Kode pola: .=Kosong, B=Biasa, T=Bola Kembar Tiga, P=Pelindung Bawah, K=Bonus
            KonfigurasiTingkat tingkat1 = BuatAtauPerbaruiAsetTingkat(
                $"{FolderTingkat}/Tingkat_01.asset",
                1,
                "Tingkat 1: Gerbang Klasik",
                8.5f, 7.0f, 12.8f,
                new[]
                {
                    "BBKBBBBBKBB",
                    "BTBBBPBBBTB",
                    "BBBBBBBBBBB",
                    ".BBPBBBPBB."
                }
            );

            KonfigurasiTingkat tingkat2 = BuatAtauPerbaruiAsetTingkat(
                $"{FolderTingkat}/Tingkat_02.asset",
                2,
                "Tingkat 2: Labirin Kaset",
                9.5f, 7.8f, 13.8f,
                new[]
                {
                    "K.BBBBBBB.K",
                    "B.BTBBBTB.B",
                    "BBBBPBPBBBB",
                    ".BBKBBBKBB.",
                    "..BTBBBTB.."
                }
            );

            KonfigurasiTingkat tingkat3 = BuatAtauPerbaruiAsetTingkat(
                $"{FolderTingkat}/Tingkat_03.asset",
                3,
                "Tingkat 3: Benteng Disko",
                10.5f, 8.5f, 14.8f,
                new[]
                {
                    "KBBTBKBBTBK",
                    "BPBBBBBBBPB",
                    "BBKBBTBBKBB",
                    "BTBBBPBBBTB",
                    "BBBBBKBBBBB",
                    "P.BBBTBBB.P"
                }
            );

            return new[] { tingkat1, tingkat2, tingkat3 };
        }

        private static KonfigurasiTingkat BuatAtauPerbaruiAsetTingkat(
            string jalur, int nomorTingkat, string judul,
            float kecepatanDasar, float kecepatanMin, float kecepatanMaks, string[] barisPola)
        {
            KonfigurasiTingkat aset = AssetDatabase.LoadAssetAtPath<KonfigurasiTingkat>(jalur);
            if (aset == null)
            {
                aset = ScriptableObject.CreateInstance<KonfigurasiTingkat>();
                AssetDatabase.CreateAsset(aset, jalur);
            }

            aset.nomorTingkat = nomorTingkat;
            aset.judulTingkat = judul;
            aset.kecepatanDasarBola = kecepatanDasar;
            aset.kecepatanMinimumBola = kecepatanMin;
            aset.kecepatanMaksimumBola = kecepatanMaks;
            aset.jumlahKolom = 11;
            aset.lebarBalok = 1.24f;
            aset.tinggiBalok = 0.48f;
            aset.jarakMendatar = 0.14f;
            aset.jarakTegak = 0.14f;
            aset.posisiAtasSusunanY = 3.45f;
            aset.skorBalokBiasa = 100;
            aset.skorBalokKhusus = 150;
            aset.skorBalokBonus = 300;
            aset.barisPola = barisPola;

            EditorUtility.SetDirty(aset);
            return aset;
        }

        // ==================== 6. PEMBUATAN CETAKAN OBJEK (PREFAB) ====================

        private struct KumpulanCetakan
        {
            public GameObject CetakanPengelolaSuara;
            public GameObject CetakanPemukul;
            public GameObject CetakanBola;
            public GameObject CetakanBalok;
            public GameObject CetakanItemPenguat;
            public GameObject CetakanPelindungBawah;
        }

        private static KumpulanCetakan BuatAtauPerbaruiCetakan(PhysicsMaterial2D bahanPantul)
        {
            KumpulanCetakan kumpulan = new KumpulanCetakan();

            // Cetakan PengelolaSuara
            GameObject objekSuara = new GameObject("PengelolaSuara");
            AudioSource sumberMusik = objekSuara.AddComponent<AudioSource>();
            AudioSource sumberEfek = objekSuara.AddComponent<AudioSource>();
            sumberMusik.loop = true;
            sumberMusik.playOnAwake = false;
            sumberEfek.loop = false;
            sumberEfek.playOnAwake = false;
            PengelolaSuara ps = objekSuara.AddComponent<PengelolaSuara>();
            AturBidangSerial(ps, "sumberMusik", sumberMusik);
            AturBidangSerial(ps, "sumberEfek", sumberEfek);
            AturBidangSerial(ps, "musikMenuUtama", MuatSuara("Musik_MenuUtama"));
            AturBidangSerial(ps, "musikPermainan", MuatSuara("Musik_Permainan"));
            AturBidangSerial(ps, "efekPantulPemukul", MuatSuara("Efek_PantulPemukul"));
            AturBidangSerial(ps, "efekPantulDinding", MuatSuara("Efek_PantulDinding"));
            AturBidangSerial(ps, "efekBalokHancur", MuatSuara("Efek_BalokHancur"));
            AturBidangSerial(ps, "efekBalokBonus", MuatSuara("Efek_BalokBonus"));
            AturBidangSerial(ps, "efekAmbilPenguat", MuatSuara("Efek_AmbilPenguat"));
            AturBidangSerial(ps, "efekBolaKembarTiga", MuatSuara("Efek_BolaKembarTiga"));
            AturBidangSerial(ps, "efekAktifPelindung", MuatSuara("Efek_AktifPelindung"));
            AturBidangSerial(ps, "efekPantulPelindung", MuatSuara("Efek_PantulPelindung"));
            AturBidangSerial(ps, "efekKehilanganNyawa", MuatSuara("Efek_KehilanganNyawa"));
            AturBidangSerial(ps, "efekMenangTingkat", MuatSuara("Efek_MenangTingkat"));
            AturBidangSerial(ps, "efekPermainanBerakhir", MuatSuara("Efek_PermainanBerakhir"));
            AturBidangSerial(ps, "efekKlikTombol", MuatSuara("Efek_KlikTombol"));
            kumpulan.CetakanPengelolaSuara = SimpanCetakan(objekSuara, $"{FolderCetakan}/PengelolaSuara.prefab");

            // Cetakan Pemukul
            GameObject objekPemukul = new GameObject("Pemukul");
            SpriteRenderer gambarPemukul = objekPemukul.AddComponent<SpriteRenderer>();
            gambarPemukul.sprite = MuatGambar("Pemukul");
            gambarPemukul.sortingOrder = 5;
            BoxCollider2D kotakPemukul = objekPemukul.AddComponent<BoxCollider2D>();
            kotakPemukul.sharedMaterial = bahanPantul;
            objekPemukul.transform.localScale = new Vector3(1.15f, 1.0f, 1f);
            objekPemukul.AddComponent<PengendaliPemukul>();
            kumpulan.CetakanPemukul = SimpanCetakan(objekPemukul, $"{FolderCetakan}/Pemukul.prefab");

            // Cetakan Bola
            GameObject objekBola = new GameObject("Bola");
            SpriteRenderer gambarBola = objekBola.AddComponent<SpriteRenderer>();
            gambarBola.sprite = MuatGambar("Bola");
            gambarBola.sortingOrder = 10;
            Rigidbody2D fisikaBola = objekBola.AddComponent<Rigidbody2D>();
            fisikaBola.gravityScale = 0f;
            fisikaBola.drag = 0f;
            fisikaBola.angularDrag = 0f;
            fisikaBola.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            fisikaBola.interpolation = RigidbodyInterpolation2D.Interpolate;
            fisikaBola.freezeRotation = true;
            CircleCollider2D lingkaranBola = objekBola.AddComponent<CircleCollider2D>();
            lingkaranBola.sharedMaterial = bahanPantul;
            objekBola.AddComponent<PengendaliBola>();
            kumpulan.CetakanBola = SimpanCetakan(objekBola, $"{FolderCetakan}/Bola.prefab");

            // Cetakan Balok
            GameObject objekBalok = new GameObject("Balok");
            SpriteRenderer gambarBalok = objekBalok.AddComponent<SpriteRenderer>();
            gambarBalok.sprite = MuatGambar("Balok_Biasa");
            gambarBalok.sortingOrder = 3;
            BoxCollider2D kotakBalok = objekBalok.AddComponent<BoxCollider2D>();
            kotakBalok.sharedMaterial = bahanPantul;
            Balok komponenBalok = objekBalok.AddComponent<Balok>();
            AturBidangSerial(komponenBalok, "penampilGambar", gambarBalok);
            AturBidangSerial(komponenBalok, "kotakTabrakan", kotakBalok);
            AturBidangSerial(komponenBalok, "gambarBalokBiasa", MuatGambar("Balok_Biasa"));
            AturBidangSerial(komponenBalok, "gambarBalokBolaKembarTiga", MuatGambar("Balok_BolaKembarTiga"));
            AturBidangSerial(komponenBalok, "gambarBalokPelindungBawah", MuatGambar("Balok_PelindungBawah"));
            AturBidangSerial(komponenBalok, "gambarBalokBonus", MuatGambar("Balok_Bonus"));
            kumpulan.CetakanBalok = SimpanCetakan(objekBalok, $"{FolderCetakan}/Balok.prefab");

            // Cetakan ItemPenguat
            GameObject objekPenguat = new GameObject("ItemPenguat");
            SpriteRenderer gambarPenguat = objekPenguat.AddComponent<SpriteRenderer>();
            gambarPenguat.sprite = MuatGambar("Penguat_BolaKembarTiga");
            gambarPenguat.sortingOrder = 8;
            Rigidbody2D fisikaPenguat = objekPenguat.AddComponent<Rigidbody2D>();
            fisikaPenguat.bodyType = RigidbodyType2D.Kinematic;
            fisikaPenguat.gravityScale = 0f;
            fisikaPenguat.freezeRotation = true;
            fisikaPenguat.simulated = true;
            BoxCollider2D kotakPenguat = objekPenguat.AddComponent<BoxCollider2D>();
            kotakPenguat.isTrigger = true;
            ItemPenguat komponenPenguat = objekPenguat.AddComponent<ItemPenguat>();
            AturBidangSerial(komponenPenguat, "penampilGambar", gambarPenguat);
            AturBidangSerial(komponenPenguat, "gambarBolaKembarTiga", MuatGambar("Penguat_BolaKembarTiga"));
            AturBidangSerial(komponenPenguat, "gambarPelindungBawah", MuatGambar("Penguat_PelindungBawah"));
            kumpulan.CetakanItemPenguat = SimpanCetakan(objekPenguat, $"{FolderCetakan}/ItemPenguat.prefab");

            // Cetakan PelindungBawah
            GameObject objekPelindung = new GameObject("PelindungBawah");
            SpriteRenderer gambarPelindung = objekPelindung.AddComponent<SpriteRenderer>();
            gambarPelindung.sprite = MuatGambar("PelindungBawah");
            gambarPelindung.sortingOrder = 4;
            BoxCollider2D kotakPelindung = objekPelindung.AddComponent<BoxCollider2D>();
            kotakPelindung.sharedMaterial = bahanPantul;
            PengendaliPelindungBawah komponenPelindung = objekPelindung.AddComponent<PengendaliPelindungBawah>();
            AturBidangSerial(komponenPelindung, "kotakPelindung", kotakPelindung);
            AturBidangSerial(komponenPelindung, "penampilPelindung", gambarPelindung);
            objekPelindung.transform.localScale = new Vector3(8.2f, 0.85f, 1f);
            kumpulan.CetakanPelindungBawah = SimpanCetakan(objekPelindung, $"{FolderCetakan}/PelindungBawah.prefab");

            return kumpulan;
        }

        private static GameObject SimpanCetakan(GameObject sumber, string jalur)
        {
            GameObject hasil = PrefabUtility.SaveAsPrefabAsset(sumber, jalur);
            UnityEngine.Object.DestroyImmediate(sumber);
            return hasil;
        }

        // ==================== 7. ADEGAN TUNGGAL PERMAINAN UTAMA (16:9) ====================

        private static void HapusAdeganLamaJikaAda()
        {
            string[] adeganLama = { $"{FolderAdegan}/MenuUtama.unity", $"{FolderAdegan}/Permainan.unity" };
            foreach (string jalur in adeganLama)
            {
                if (File.Exists(jalur))
                {
                    AssetDatabase.DeleteAsset(jalur);
                }
            }
        }

        private static void BangunAdeganUtama(KumpulanCetakan cetakan, PhysicsMaterial2D bahanPantul)
        {
            Scene adegan = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Muat ulang aset tingkat & cetakan secara segar setelah NewScene agar referensi tidak pernah kosong
            KonfigurasiTingkat[] daftarTingkat = new[]
            {
                AssetDatabase.LoadAssetAtPath<KonfigurasiTingkat>($"{FolderTingkat}/Tingkat_01.asset"),
                AssetDatabase.LoadAssetAtPath<KonfigurasiTingkat>($"{FolderTingkat}/Tingkat_02.asset"),
                AssetDatabase.LoadAssetAtPath<KonfigurasiTingkat>($"{FolderTingkat}/Tingkat_03.asset")
            };

            GameObject pfSuara = AssetDatabase.LoadAssetAtPath<GameObject>($"{FolderCetakan}/PengelolaSuara.prefab");
            GameObject pfPemukul = AssetDatabase.LoadAssetAtPath<GameObject>($"{FolderCetakan}/Pemukul.prefab");
            GameObject pfBola = AssetDatabase.LoadAssetAtPath<GameObject>($"{FolderCetakan}/Bola.prefab");
            GameObject pfBalok = AssetDatabase.LoadAssetAtPath<GameObject>($"{FolderCetakan}/Balok.prefab");
            GameObject pfPenguat = AssetDatabase.LoadAssetAtPath<GameObject>($"{FolderCetakan}/ItemPenguat.prefab");
            GameObject pfPelindung = AssetDatabase.LoadAssetAtPath<GameObject>($"{FolderCetakan}/PelindungBawah.prefab");

            BuatKameraUtama();
            BuatSistemKejadian();
            PrefabUtility.InstantiatePrefab(pfSuara != null ? pfSuara : cetakan.CetakanPengelolaSuara);

            // Arena & Dinding Batas
            GameObject objekBatas = new GameObject("BatasArena");
            BatasArena batasArena = objekBatas.AddComponent<BatasArena>();

            BoxCollider2D dindingKiri = BuatDinding(objekBatas.transform, "DindingKiri", new Vector3(-8.45f, -0.45f, 0f), new Vector3(0.5f, 9.8f, 1f), bahanPantul);
            BoxCollider2D dindingKanan = BuatDinding(objekBatas.transform, "DindingKanan", new Vector3(8.45f, -0.45f, 0f), new Vector3(0.5f, 9.8f, 1f), bahanPantul);
            BoxCollider2D dindingAtas = BuatDinding(objekBatas.transform, "DindingAtas", new Vector3(0f, 4.35f, 0f), new Vector3(17.4f, 0.5f, 1f), bahanPantul);

            AturBidangSerial(batasArena, "dindingKiri", dindingKiri);
            AturBidangSerial(batasArena, "dindingKanan", dindingKanan);
            AturBidangSerial(batasArena, "dindingAtas", dindingAtas);

            // Zona Jatuh di bawah Pelindung Bawah
            GameObject objekZonaJatuh = new GameObject("ZonaJatuh");
            objekZonaJatuh.transform.position = new Vector3(0f, -5.20f, 0f);
            BoxCollider2D kotakJatuh = objekZonaJatuh.AddComponent<BoxCollider2D>();
            kotakJatuh.isTrigger = true;
            kotakJatuh.size = new Vector2(20f, 0.6f);
            objekZonaJatuh.AddComponent<ZonaJatuh>();

            // Objek Pemukul & Pelindung Bawah
            GameObject instansiPemukul = (GameObject)PrefabUtility.InstantiatePrefab(pfPemukul != null ? pfPemukul : cetakan.CetakanPemukul);
            instansiPemukul.transform.position = new Vector3(0f, -3.85f, 0f);
            PengendaliPemukul pengendaliPemukul = instansiPemukul.GetComponent<PengendaliPemukul>();
            AturBidangSerial(pengendaliPemukul, "batasArena", batasArena);
            instansiPemukul.SetActive(false); // Disembunyikan saat di Menu Utama

            GameObject instansiPelindung = (GameObject)PrefabUtility.InstantiatePrefab(pfPelindung != null ? pfPelindung : cetakan.CetakanPelindungBawah);
            instansiPelindung.transform.position = new Vector3(0f, -4.42f, 0f);
            PengendaliPelindungBawah pengendaliPelindung = instansiPelindung.GetComponent<PengendaliPelindungBawah>();

            GameObject wadahBalok = new GameObject("WadahBalok");
            GameObject wadahObjekDinamis = new GameObject("WadahObjekDinamis");

            // PengelolaPermainan
            GameObject objekPengelola = new GameObject("PengelolaPermainan");
            PengelolaPermainan pengelola = objekPengelola.AddComponent<PengelolaPermainan>();
            AturBidangSerial(pengelola, "daftarTingkat", daftarTingkat);
            AturBidangSerial(pengelola, "nyawaAwal", 3);
            AturBidangSerial(pengelola, "durasiPelindungBawah", 8f);
            AturBidangSerial(pengelola, "cetakanBola", (pfBola != null ? pfBola : cetakan.CetakanBola).GetComponent<PengendaliBola>());
            AturBidangSerial(pengelola, "cetakanBalok", (pfBalok != null ? pfBalok : cetakan.CetakanBalok).GetComponent<Balok>());
            AturBidangSerial(pengelola, "cetakanItemPenguat", (pfPenguat != null ? pfPenguat : cetakan.CetakanItemPenguat).GetComponent<ItemPenguat>());
            AturBidangSerial(pengelola, "pemukul", pengendaliPemukul);
            AturBidangSerial(pengelola, "pelindungBawah", pengendaliPelindung);
            AturBidangSerial(pengelola, "batasArena", batasArena);
            AturBidangSerial(pengelola, "wadahBalok", wadahBalok.transform);
            AturBidangSerial(pengelola, "wadahObjekDinamis", wadahObjekDinamis.transform);

            // Kanvas Tunggal & PengelolaAntarmuka
            Canvas kanvas = BuatKanvasRetro("KanvasUtama");
            PengelolaAntarmuka antarmuka = kanvas.gameObject.AddComponent<PengelolaAntarmuka>();

            // 1. Bilah Informasi Atas (tampil saat bermain, sembunyi saat di Menu Utama)
            GameObject bilahAtas = new GameObject("BilahInformasiAtas", typeof(RectTransform), typeof(Image));
            bilahAtas.transform.SetParent(kanvas.transform, false);
            RectTransform rtBilah = bilahAtas.GetComponent<RectTransform>();
            rtBilah.anchorMin = new Vector2(0f, 1f);
            rtBilah.anchorMax = new Vector2(1f, 1f);
            rtBilah.pivot = new Vector2(0.5f, 1f);
            rtBilah.anchoredPosition = Vector2.zero;
            rtBilah.sizeDelta = new Vector2(0f, 82f);
            bilahAtas.GetComponent<Image>().color = WarnaUnguGelap;

            TMP_Text teksSkor = BuatTeksBilahAtas(bilahAtas.transform, "TeksSkor", "SKOR: 0", 34, WarnaKrem, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(360f, 60f), TextAlignmentOptions.MidlineLeft);
            TMP_Text teksTingkat = BuatTeksBilahAtas(bilahAtas.transform, "TeksTingkat", "TINGKAT 1/3", 34, WarnaOker, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-120f, 0f), new Vector2(340f, 60f), TextAlignmentOptions.Midline);
            TMP_Text teksPelindung = BuatTeksBilahAtas(bilahAtas.transform, "TeksStatusPelindung", "PELINDUNG: 8 dtk", 28, WarnaTerracotta, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(210f, 0f), new Vector2(320f, 60f), TextAlignmentOptions.Midline);
            teksPelindung.gameObject.SetActive(false);

            TMP_Text teksNyawa = BuatTeksBilahAtas(bilahAtas.transform, "TeksNyawa", "NYAWA: 3", 34, WarnaHijauSage, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-240f, 0f), new Vector2(260f, 60f), TextAlignmentOptions.MidlineRight);

            Button tombolJeda = BuatTombolRetro(bilahAtas.transform, "TombolJeda", "JEDA", new Vector2(-110f, 0f), new Vector2(160f, 54f), WarnaOker, WarnaUnguGelap);
            RectTransform rtTombolJeda = tombolJeda.GetComponent<RectTransform>();
            rtTombolJeda.anchorMin = new Vector2(1f, 0.5f);
            rtTombolJeda.anchorMax = new Vector2(1f, 0.5f);
            rtTombolJeda.pivot = new Vector2(0.5f, 0.5f);
            rtTombolJeda.anchoredPosition = new Vector2(-110f, 0f);
            bilahAtas.SetActive(false);

            // 2. Panel Menu Utama (dengan 3 tombol pemilihan tingkat)
            GameObject panelUtama = BuatPanelLapisan(kanvas.transform, "PanelMenuUtama", new Vector2(980f, 820f));
            BuatTeksTmp(panelUtama.transform, "TeksJudul", "RETRO GRID BREAKER", 62, WarnaKrem, new Vector2(0f, 300f), new Vector2(880f, 85f), FontStyles.Bold);
            BuatTeksTmp(panelUtama.transform, "TeksSubjudul", "EDISI ARKADE KLASIK 70-AN", 26, WarnaOker, new Vector2(0f, 232f), new Vector2(760f, 44f), FontStyles.Bold);

            BuatGarisWarna(panelUtama.transform, "GarisAksen1", new Vector2(0f, 192f), new Vector2(680f, 6f), WarnaHijauSage);
            BuatGarisWarna(panelUtama.transform, "GarisAksen2", new Vector2(0f, 182f), new Vector2(680f, 6f), WarnaTerracotta);

            Button tombolMulai = BuatTombolRetro(panelUtama.transform, "TombolMulai", "MULAI PERMAINAN", new Vector2(0f, 114f), new Vector2(520f, 68f), WarnaOker, WarnaUnguGelap);

            BuatTeksTmp(panelUtama.transform, "LabelPilihTingkat", "PILIH TINGKAT:", 22, WarnaKrem, new Vector2(0f, 48f), new Vector2(520f, 36f), FontStyles.Bold);
            Button tombolTingkat1 = BuatTombolRetro(panelUtama.transform, "TombolTingkat1", "TINGKAT 1", new Vector2(-178f, -10f), new Vector2(164f, 60f), WarnaHijauSage, WarnaUnguGelap);
            Button tombolTingkat2 = BuatTombolRetro(panelUtama.transform, "TombolTingkat2", "TINGKAT 2", new Vector2(0f, -10f), new Vector2(164f, 60f), WarnaOker, WarnaUnguGelap);
            Button tombolTingkat3 = BuatTombolRetro(panelUtama.transform, "TombolTingkat3", "TINGKAT 3", new Vector2(178f, -10f), new Vector2(164f, 60f), WarnaTerracotta, WarnaKrem);

            Button tombolPengaturan = BuatTombolRetro(panelUtama.transform, "TombolPengaturan", "PENGATURAN", new Vector2(0f, -106f), new Vector2(520f, 64f), WarnaHijauSage, WarnaUnguGelap);
            Button tombolCaraBermain = BuatTombolRetro(panelUtama.transform, "TombolCaraBermain", "CARA BERMAIN", new Vector2(0f, -188f), new Vector2(520f, 64f), WarnaKrem, WarnaUnguGelap);
            Button tombolKeluar = BuatTombolRetro(panelUtama.transform, "TombolKeluar", "KELUAR", new Vector2(0f, -270f), new Vector2(520f, 64f), WarnaTerracotta, WarnaKrem);

            // 3. Panel Cara Bermain
            GameObject panelCara = BuatPanelLapisan(kanvas.transform, "PanelCaraBermain", new Vector2(1080f, 760f));
            BuatTeksTmp(panelCara.transform, "JudulCaraBermain", "CARA BERMAIN & PANDUAN BALOK", 40, WarnaKrem, new Vector2(0f, 295f), new Vector2(960f, 60f), FontStyles.Bold);
            BuatGarisWarna(panelCara.transform, "GarisCaraBermain", new Vector2(0f, 245f), new Vector2(920f, 5f), WarnaOker);
            string teksPanduan =
                "KONTROL PERMAINAN:\n" +
                "- Gerak Pemukul: Tombol A / D, Panah Kiri / Kanan, atau Gerak Tetikus Mendatar\n" +
                "- Luncurkan Bola: Spasi atau Klik Kiri\n" +
                "- Jeda Permainan: Escape, P, atau Tombol Jeda di Bilah Atas\n\n" +
                "JENIS BALOK RETRO 70-AN:\n" +
                "- Hijau Sage: Balok Biasa (Skor Standar)\n" +
                "- Oker: Balok Khusus 'Bola Kembar Tiga' (Total 3 Bola Aktif)\n" +
                "- Terracotta: Balok Khusus 'Pelindung Bawah' (Penghalang Sementara)\n" +
                "- Krem: Balok Bonus (Skor Lebih Tinggi)\n\n" +
                "ATURAN NYAWA: Mulai dengan 3 nyawa. Nyawa hanya berkurang 1 saat SELURUH bola jatuh.";
            TMP_Text isiPanduan = BuatTeksTmp(panelCara.transform, "IsiPanduan", teksPanduan, 24, WarnaKrem, new Vector2(0f, 5f), new Vector2(920f, 430f), FontStyles.Normal);
            isiPanduan.alignment = TextAlignmentOptions.TopLeft;
            Button tombolTutupCara = BuatTombolRetro(panelCara.transform, "TombolTutupCaraBermain", "KEMBALI", new Vector2(0f, -295f), new Vector2(320f, 66f), WarnaOker, WarnaUnguGelap);
            panelCara.SetActive(false);

            // 4. Panel Jeda
            GameObject panelJeda = BuatPanelLapisan(kanvas.transform, "PanelJeda", new Vector2(680f, 580f));
            BuatTeksTmp(panelJeda.transform, "JudulJeda", "PERMAINAN DIJEDA", 46, WarnaKrem, new Vector2(0f, 200f), new Vector2(600f, 70f), FontStyles.Bold);
            Button tombolLanjutkan = BuatTombolRetro(panelJeda.transform, "TombolLanjutkan", "LANJUTKAN", new Vector2(0f, 75f), new Vector2(420f, 68f), WarnaOker, WarnaUnguGelap);
            Button tombolUlangiJeda = BuatTombolRetro(panelJeda.transform, "TombolUlangiDariJeda", "ULANGI PERMAINAN", new Vector2(0f, -15f), new Vector2(420f, 68f), WarnaHijauSage, WarnaUnguGelap);
            Button tombolPengaturanJeda = BuatTombolRetro(panelJeda.transform, "TombolPengaturanDariJeda", "PENGATURAN", new Vector2(0f, -105f), new Vector2(420f, 68f), WarnaKrem, WarnaUnguGelap);
            Button tombolMenuJeda = BuatTombolRetro(panelJeda.transform, "TombolMenuUtamaDariJeda", "MENU UTAMA", new Vector2(0f, -195f), new Vector2(420f, 68f), WarnaTerracotta, WarnaKrem);
            panelJeda.SetActive(false);

            // 5. Panel Pengaturan Suara
            ReferensiPanelPengaturan refPengaturan = BuatPanelPengaturan(kanvas.transform);
            refPengaturan.Panel.SetActive(false);

            // 6. Panel Kemenangan
            GameObject panelKemenangan = BuatPanelLapisan(kanvas.transform, "PanelKemenangan", new Vector2(820f, 580f));
            TMP_Text judulMenang = BuatTeksTmp(panelKemenangan.transform, "JudulKemenangan", "TINGKAT SELESAI!", 46, WarnaKrem, new Vector2(0f, 200f), new Vector2(760f, 70f), FontStyles.Bold);
            TMP_Text pesanMenang = BuatTeksTmp(panelKemenangan.transform, "PesanKemenangan", "Selamat! Kamu berhasil menyelesaikan tingkat ini.", 28, WarnaHijauSage, new Vector2(0f, 115f), new Vector2(740f, 80f), FontStyles.Normal);
            TMP_Text skorMenang = BuatTeksTmp(panelKemenangan.transform, "SkorKemenangan", "SKOR AKHIR: 0", 38, WarnaOker, new Vector2(0f, 30f), new Vector2(640f, 60f), FontStyles.Bold);
            Button tombolLanjutTingkat = BuatTombolRetro(panelKemenangan.transform, "TombolLanjutTingkat", "LANJUT KE TINGKAT BERIKUTNYA", new Vector2(0f, -75f), new Vector2(560f, 72f), WarnaOker, WarnaUnguGelap);
            Button tombolUlangiMenang = BuatTombolRetro(panelKemenangan.transform, "TombolUlangiDariKemenangan", "ULANGI PERMAINAN", new Vector2(0f, -75f), new Vector2(460f, 72f), WarnaHijauSage, WarnaUnguGelap);
            Button tombolMenuMenang = BuatTombolRetro(panelKemenangan.transform, "TombolMenuUtamaDariKemenangan", "MENU UTAMA", new Vector2(0f, -175f), new Vector2(460f, 68f), WarnaTerracotta, WarnaKrem);
            panelKemenangan.SetActive(false);

            // 7. Panel Permainan Berakhir
            GameObject panelKalah = BuatPanelLapisan(kanvas.transform, "PanelKalah", new Vector2(740f, 520f));
            BuatTeksTmp(panelKalah.transform, "JudulKalah", "PERMAINAN BERAKHIR", 48, WarnaTerracotta, new Vector2(0f, 175f), new Vector2(680f, 70f), FontStyles.Bold);
            BuatTeksTmp(panelKalah.transform, "PesanKalah", "Seluruh nyawa telah habis. Coba lagi!", 28, WarnaKrem, new Vector2(0f, 100f), new Vector2(660f, 55f), FontStyles.Normal);
            TMP_Text skorKalah = BuatTeksTmp(panelKalah.transform, "SkorKalah", "SKOR AKHIR: 0", 38, WarnaOker, new Vector2(0f, 25f), new Vector2(600f, 60f), FontStyles.Bold);
            Button tombolUlangiKalah = BuatTombolRetro(panelKalah.transform, "TombolUlangiDariKalah", "ULANGI PERMAINAN", new Vector2(0f, -80f), new Vector2(440f, 70f), WarnaOker, WarnaUnguGelap);
            Button tombolMenuKalah = BuatTombolRetro(panelKalah.transform, "TombolMenuUtamaDariKalah", "MENU UTAMA", new Vector2(0f, -175f), new Vector2(440f, 68f), WarnaTerracotta, WarnaKrem);
            panelKalah.SetActive(false);

            // Hubungkan seluruh referensi PengelolaAntarmuka
            AturBidangSerial(antarmuka, "panelMenuUtama", panelUtama);
            AturBidangSerial(antarmuka, "panelCaraBermain", panelCara);
            AturBidangSerial(antarmuka, "tombolMulai", tombolMulai);
            AturBidangSerial(antarmuka, "tombolPilihTingkat1", tombolTingkat1);
            AturBidangSerial(antarmuka, "tombolPilihTingkat2", tombolTingkat2);
            AturBidangSerial(antarmuka, "tombolPilihTingkat3", tombolTingkat3);
            AturBidangSerial(antarmuka, "tombolPengaturanMenu", tombolPengaturan);
            AturBidangSerial(antarmuka, "tombolCaraBermain", tombolCaraBermain);
            AturBidangSerial(antarmuka, "tombolTutupCaraBermain", tombolTutupCara);
            AturBidangSerial(antarmuka, "tombolKeluar", tombolKeluar);

            AturBidangSerial(antarmuka, "bilahInformasiAtas", bilahAtas);
            AturBidangSerial(antarmuka, "teksSkor", teksSkor);
            AturBidangSerial(antarmuka, "teksNyawa", teksNyawa);
            AturBidangSerial(antarmuka, "teksTingkat", teksTingkat);
            AturBidangSerial(antarmuka, "teksStatusPelindung", teksPelindung);
            AturBidangSerial(antarmuka, "tombolJedaBilahAtas", tombolJeda);

            AturBidangSerial(antarmuka, "panelJeda", panelJeda);
            AturBidangSerial(antarmuka, "tombolLanjutkan", tombolLanjutkan);
            AturBidangSerial(antarmuka, "tombolUlangiDariJeda", tombolUlangiJeda);
            AturBidangSerial(antarmuka, "tombolPengaturanDariJeda", tombolPengaturanJeda);
            AturBidangSerial(antarmuka, "tombolMenuUtamaDariJeda", tombolMenuJeda);

            AturBidangSerial(antarmuka, "panelPengaturan", refPengaturan.Panel);
            AturBidangSerial(antarmuka, "penggeserVolumeMusik", refPengaturan.PenggeserMusik);
            AturBidangSerial(antarmuka, "penggeserVolumeEfek", refPengaturan.PenggeserEfek);
            AturBidangSerial(antarmuka, "teksNilaiVolumeMusik", refPengaturan.TeksNilaiMusik);
            AturBidangSerial(antarmuka, "teksNilaiVolumeEfek", refPengaturan.TeksNilaiEfek);
            AturBidangSerial(antarmuka, "tombolTutupPengaturan", refPengaturan.TombolTutup);

            AturBidangSerial(antarmuka, "panelKemenangan", panelKemenangan);
            AturBidangSerial(antarmuka, "teksJudulKemenangan", judulMenang);
            AturBidangSerial(antarmuka, "teksPesanKemenangan", pesanMenang);
            AturBidangSerial(antarmuka, "teksSkorKemenangan", skorMenang);
            AturBidangSerial(antarmuka, "tombolLanjutTingkat", tombolLanjutTingkat);
            AturBidangSerial(antarmuka, "tombolUlangiDariKemenangan", tombolUlangiMenang);
            AturBidangSerial(antarmuka, "tombolMenuUtamaDariKemenangan", tombolMenuMenang);

            AturBidangSerial(antarmuka, "panelKalah", panelKalah);
            AturBidangSerial(antarmuka, "teksSkorKalah", skorKalah);
            AturBidangSerial(antarmuka, "tombolUlangiDariKalah", tombolUlangiKalah);
            AturBidangSerial(antarmuka, "tombolMenuUtamaDariKalah", tombolMenuKalah);

            EditorSceneManager.SaveScene(adegan, JalurAdeganUtama);
        }

        // ==================== 8. DAFTAR BANGUN & PEMERIKSAAN ====================

        private static void AturDaftarBangunAdegan()
        {
            // Pertahankan adegan milik tim lain (misalnya Scene_MainMenu) dan tambahkan Scene_RetroGridBreaker bila belum ada
            List<EditorBuildSettingsScene> daftar = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool sudahTerdaftar = false;
            for (int i = 0; i < daftar.Count; i++)
            {
                if (daftar[i].path == JalurAdeganUtama)
                {
                    daftar[i].enabled = true;
                    sudahTerdaftar = true;
                    break;
                }
            }
            if (!sudahTerdaftar)
            {
                daftar.Add(new EditorBuildSettingsScene(JalurAdeganUtama, true));
            }
            EditorBuildSettings.scenes = daftar.ToArray();
        }

        private static void PeriksaHasilProyek(List<string> daftarMasalah)
        {
            PhysicsMaterial2D bahan = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(JalurBahanPantul);
            if (bahan == null) daftarMasalah.Add("BahanPantulBola.physicsMaterial2D tidak ditemukan.");
            else if (Mathf.Abs(bahan.friction) > 0.001f || Mathf.Abs(bahan.bounciness - 1f) > 0.001f)
                daftarMasalah.Add("BahanPantulBola harus memiliki gesekan 0 dan pantulan 1.");

            for (int i = 1; i <= 3; i++)
            {
                KonfigurasiTingkat tingkat = AssetDatabase.LoadAssetAtPath<KonfigurasiTingkat>($"{FolderTingkat}/Tingkat_0{i}.asset");
                if (tingkat == null) daftarMasalah.Add($"Tingkat_0{i}.asset tidak ditemukan.");
                else if (tingkat.barisPola == null || tingkat.barisPola.Length == 0) daftarMasalah.Add($"Tingkat_0{i}.asset tidak memiliki pola balok.");
            }

            string[] namaCetakan = { "PengelolaSuara", "Pemukul", "Bola", "Balok", "ItemPenguat", "PelindungBawah" };
            foreach (string nama in namaCetakan)
            {
                GameObject cetakan = AssetDatabase.LoadAssetAtPath<GameObject>($"{FolderCetakan}/{nama}.prefab");
                if (cetakan == null) daftarMasalah.Add($"Cetakan {nama}.prefab tidak ditemukan.");
            }

            GameObject cetakanBola = AssetDatabase.LoadAssetAtPath<GameObject>($"{FolderCetakan}/Bola.prefab");
            if (cetakanBola != null)
            {
                Rigidbody2D rb = cetakanBola.GetComponent<Rigidbody2D>();
                if (rb == null || rb.collisionDetectionMode != CollisionDetectionMode2D.Continuous)
                {
                    daftarMasalah.Add("Bola.prefab harus menggunakan CollisionDetectionMode2D.Continuous.");
                }
            }

            if (!File.Exists(JalurAdeganUtama)) daftarMasalah.Add("Adegan Scene_RetroGridBreaker.unity tidak ditemukan.");

            bool adaDiDaftarBangun = false;
            foreach (EditorBuildSettingsScene sc in EditorBuildSettings.scenes)
            {
                if (sc.path == JalurAdeganUtama && sc.enabled)
                {
                    adaDiDaftarBangun = true;
                    break;
                }
            }
            if (!adaDiDaftarBangun)
            {
                daftarMasalah.Add("Scene_RetroGridBreaker.unity belum terdaftar aktif di Build Settings.");
            }

            PengelolaPermainan pengelola = UnityEngine.Object.FindFirstObjectByType<PengelolaPermainan>();
            if (pengelola != null)
            {
                SerializedObject so = new SerializedObject(pengelola);
                SerializedProperty propTingkat = so.FindProperty("daftarTingkat");
                if (propTingkat == null || propTingkat.arraySize < 3)
                {
                    daftarMasalah.Add("daftarTingkat pada PengelolaPermainan kurang dari 3 tingkat.");
                }
                else
                {
                    for (int i = 0; i < propTingkat.arraySize; i++)
                    {
                        if (propTingkat.GetArrayElementAtIndex(i).objectReferenceValue == null)
                        {
                            daftarMasalah.Add($"daftarTingkat indeks {i} pada PengelolaPermainan bernilai kosong.");
                        }
                    }
                }
            }
        }

        // ==================== PEMBANTU ANTARMUKA & OBJEK ADEGAN ====================

        private struct ReferensiPanelPengaturan
        {
            public GameObject Panel;
            public Slider PenggeserMusik;
            public Slider PenggeserEfek;
            public TMP_Text TeksNilaiMusik;
            public TMP_Text TeksNilaiEfek;
            public Button TombolTutup;
        }

        private static ReferensiPanelPengaturan BuatPanelPengaturan(Transform induk)
        {
            ReferensiPanelPengaturan refPanel = new ReferensiPanelPengaturan();
            refPanel.Panel = BuatPanelLapisan(induk, "PanelPengaturan", new Vector2(760f, 540f));

            BuatTeksTmp(refPanel.Panel.transform, "JudulPengaturan", "PENGATURAN SUARA", 42, WarnaKrem, new Vector2(0f, 190f), new Vector2(640f, 60f), FontStyles.Bold);
            BuatGarisWarna(refPanel.Panel.transform, "GarisPengaturan", new Vector2(0f, 145f), new Vector2(560f, 4f), WarnaOker);

            TMP_Text lblMusik = BuatTeksTmp(refPanel.Panel.transform, "LabelMusik", "VOLUME MUSIK", 28, WarnaHijauSage, new Vector2(-70f, 82f), new Vector2(420f, 44f), FontStyles.Bold);
            lblMusik.alignment = TextAlignmentOptions.MidlineLeft;
            refPanel.TeksNilaiMusik = BuatTeksTmp(refPanel.Panel.transform, "NilaiMusik", "55%", 28, WarnaKrem, new Vector2(210f, 82f), new Vector2(140f, 44f), FontStyles.Bold);
            refPanel.TeksNilaiMusik.alignment = TextAlignmentOptions.MidlineRight;
            refPanel.PenggeserMusik = BuatPenggeserRetro(refPanel.Panel.transform, "PenggeserMusik", new Vector2(0f, 28f), new Vector2(560f, 34f), 0.55f);

            TMP_Text lblEfek = BuatTeksTmp(refPanel.Panel.transform, "LabelEfek", "VOLUME EFEK SUARA", 28, WarnaHijauSage, new Vector2(-70f, -52f), new Vector2(420f, 44f), FontStyles.Bold);
            lblEfek.alignment = TextAlignmentOptions.MidlineLeft;
            refPanel.TeksNilaiEfek = BuatTeksTmp(refPanel.Panel.transform, "NilaiEfek", "85%", 28, WarnaKrem, new Vector2(210f, -52f), new Vector2(140f, 44f), FontStyles.Bold);
            refPanel.TeksNilaiEfek.alignment = TextAlignmentOptions.MidlineRight;
            refPanel.PenggeserEfek = BuatPenggeserRetro(refPanel.Panel.transform, "PenggeserEfek", new Vector2(0f, -106f), new Vector2(560f, 34f), 0.85f);

            refPanel.TombolTutup = BuatTombolRetro(refPanel.Panel.transform, "TombolTutupPengaturan", "TUTUP", new Vector2(0f, -198f), new Vector2(320f, 66f), WarnaOker, WarnaUnguGelap);
            return refPanel;
        }

        private static void BuatKameraUtama()
        {
            GameObject objekKamera = new GameObject("KameraUtama");
            objekKamera.tag = "MainCamera";
            Camera kamera = objekKamera.AddComponent<Camera>();
            kamera.orthographic = true;
            kamera.orthographicSize = 5f;
            kamera.clearFlags = CameraClearFlags.SolidColor;
            kamera.backgroundColor = WarnaUnguLatar;
            kamera.transform.position = new Vector3(0f, 0f, -10f);
            objekKamera.AddComponent<AudioListener>();

            // Tambahkan Cahaya Global 2D otomatis bila proyek memakai URP 2D agar gambar tidak gelap
            TambahkanCahayaGlobal2DJikaUrp();
        }

        private static void TambahkanCahayaGlobal2DJikaUrp()
        {
            Type tipeCahaya2D = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            if (tipeCahaya2D == null)
            {
                return;
            }

            GameObject objekCahaya = new GameObject("CahayaGlobal2D");
            Component cahaya = objekCahaya.AddComponent(tipeCahaya2D);
            SerializedObject serial = new SerializedObject(cahaya);

            SerializedProperty jenisCahaya = serial.FindProperty("m_LightType");
            if (jenisCahaya != null)
            {
                // 4 = Global pada Light2D.LightType URP 2D
                jenisCahaya.intValue = 4;
            }

            SerializedProperty intensitas = serial.FindProperty("m_Intensity");
            if (intensitas != null)
            {
                intensitas.floatValue = 1f;
            }

            SerializedProperty warna = serial.FindProperty("m_Color");
            if (warna != null)
            {
                warna.colorValue = Color.white;
            }

            serial.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuatSistemKejadian()
        {
            GameObject objekSistem = new GameObject("SistemKejadian");
            objekSistem.AddComponent<EventSystem>();
            objekSistem.AddComponent<StandaloneInputModule>();
        }

        private static Canvas BuatKanvasRetro(string nama)
        {
            GameObject objekKanvas = new GameObject(nama);
            Canvas kanvas = objekKanvas.AddComponent<Canvas>();
            kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            kanvas.sortingOrder = 100;

            CanvasScaler penskala = objekKanvas.AddComponent<CanvasScaler>();
            penskala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            penskala.referenceResolution = new Vector2(1920f, 1080f);
            penskala.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            penskala.matchWidthOrHeight = 0.5f;

            objekKanvas.AddComponent<GraphicRaycaster>();
            return kanvas;
        }

        private static BoxCollider2D BuatDinding(Transform induk, string nama, Vector3 posisi, Vector3 skala, PhysicsMaterial2D bahan)
        {
            GameObject objekDinding = new GameObject(nama);
            objekDinding.transform.SetParent(induk, false);
            objekDinding.transform.position = posisi;
            objekDinding.transform.localScale = skala;

            SpriteRenderer penampil = objekDinding.AddComponent<SpriteRenderer>();
            penampil.sprite = MuatGambar("DindingArena");
            penampil.sortingOrder = 1;

            BoxCollider2D kotak = objekDinding.AddComponent<BoxCollider2D>();
            kotak.sharedMaterial = bahan;
            return kotak;
        }

        private static GameObject BuatPanelLapisan(Transform induk, string nama, Vector2 ukuranKartu)
        {
            GameObject latarGelap = new GameObject(nama, typeof(RectTransform), typeof(Image));
            latarGelap.transform.SetParent(induk, false);
            RectTransform rt = latarGelap.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            latarGelap.GetComponent<Image>().color = new Color(0.10f, 0.08f, 0.12f, 0.78f);

            BuatPanel(latarGelap.transform, $"{nama}_Kartu", ukuranKartu, WarnaUnguGelap);
            return latarGelap;
        }

        private static GameObject BuatPanel(Transform induk, string nama, Vector2 ukuran, Color warnaLatar)
        {
            // Lapis luar: bingkai tajam 8 piksel berwarna Oker agar tidak pernah melar di segala ukuran layar
            GameObject bingkai = new GameObject(nama, typeof(RectTransform), typeof(Image));
            bingkai.transform.SetParent(induk, false);
            RectTransform rt = bingkai.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = ukuran;
            bingkai.GetComponent<Image>().color = WarnaOker;

            // Lapis dalam: latar ungu gelap dengan jarak tepi tetap 8 piksel
            GameObject isi = new GameObject("LatarDalam", typeof(RectTransform), typeof(Image));
            isi.transform.SetParent(bingkai.transform, false);
            RectTransform rtIsi = isi.GetComponent<RectTransform>();
            rtIsi.anchorMin = Vector2.zero;
            rtIsi.anchorMax = Vector2.one;
            rtIsi.offsetMin = new Vector2(8f, 8f);
            rtIsi.offsetMax = new Vector2(-8f, -8f);
            isi.GetComponent<Image>().color = warnaLatar;

            return bingkai;
        }

        private static void BuatGarisWarna(Transform induk, string nama, Vector2 posisi, Vector2 ukuran, Color warna)
        {
            GameObject objek = new GameObject(nama, typeof(RectTransform), typeof(Image));
            objek.transform.SetParent(induk, false);
            RectTransform rt = objek.GetComponent<RectTransform>();
            rt.anchoredPosition = posisi;
            rt.sizeDelta = ukuran;
            objek.GetComponent<Image>().color = warna;
        }

        private static TMP_Text BuatTeksTmp(Transform induk, string nama, string isi, float ukuranHuruf, Color warna, Vector2 posisi, Vector2 ukuran, FontStyles gaya)
        {
            GameObject objek = new GameObject(nama, typeof(RectTransform));
            objek.transform.SetParent(induk, false);
            RectTransform rt = objek.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = posisi;
            rt.sizeDelta = ukuran;

            TextMeshProUGUI teks = objek.AddComponent<TextMeshProUGUI>();
            teks.text = isi;
            teks.fontSize = ukuranHuruf;
            teks.color = warna;
            teks.fontStyle = gaya;
            teks.alignment = TextAlignmentOptions.Center;
            teks.enableWordWrapping = true;

            TMP_FontAsset huruf = AmbilHurufTmpAman();
            if (huruf != null)
            {
                teks.font = huruf;
            }
            return teks;
        }

        private static TMP_Text BuatTeksBilahAtas(
            Transform induk, string nama, string isi, float ukuranHuruf, Color warna,
            Vector2 jangkarMin, Vector2 jangkarMaks, Vector2 poros, Vector2 posisi, Vector2 ukuran,
            TextAlignmentOptions perataan)
        {
            TMP_Text teks = BuatTeksTmp(induk, nama, isi, ukuranHuruf, warna, posisi, ukuran, FontStyles.Bold);
            RectTransform rt = teks.GetComponent<RectTransform>();
            rt.anchorMin = jangkarMin;
            rt.anchorMax = jangkarMaks;
            rt.pivot = poros;
            rt.anchoredPosition = posisi;
            teks.alignment = perataan;
            return teks;
        }

        private static Button BuatTombolRetro(Transform induk, string nama, string label, Vector2 posisi, Vector2 ukuran, Color warnaLatar, Color warnaTeks)
        {
            GameObject objek = new GameObject(nama, typeof(RectTransform), typeof(Image), typeof(Button));
            objek.transform.SetParent(induk, false);
            RectTransform rt = objek.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = posisi;
            rt.sizeDelta = ukuran;

            Image gambar = objek.GetComponent<Image>();
            // Gunakan warna putih pada Image agar ColorBlock Button tidak mengalikan warna dua kali
            gambar.color = Color.white;

            Button tombol = objek.GetComponent<Button>();
            ColorBlock blokWarna = tombol.colors;
            blokWarna.normalColor = warnaLatar;
            blokWarna.highlightedColor = UbahKecerahan(warnaLatar, 1.15f);
            blokWarna.pressedColor = UbahKecerahan(warnaLatar, 0.85f);
            blokWarna.selectedColor = warnaLatar;
            blokWarna.colorMultiplier = 1f;
            tombol.colors = blokWarna;

            TMP_Text teksLabel = BuatTeksTmp(objek.transform, "TeksTombol", label, 26, warnaTeks, Vector2.zero, ukuran - new Vector2(18f, 8f), FontStyles.Bold);
            teksLabel.enableWordWrapping = false;
            teksLabel.enableAutoSizing = true;
            teksLabel.fontSizeMin = 14f;
            teksLabel.fontSizeMax = 26f;
            teksLabel.raycastTarget = false;
            return tombol;
        }

        private static Slider BuatPenggeserRetro(Transform induk, string nama, Vector2 posisi, Vector2 ukuran, float nilaiAwal)
        {
            GameObject objek = new GameObject(nama, typeof(RectTransform), typeof(Slider));
            objek.transform.SetParent(induk, false);
            RectTransform rt = objek.GetComponent<RectTransform>();
            rt.anchoredPosition = posisi;
            rt.sizeDelta = ukuran;

            GameObject latar = new GameObject("LatarPenggeser", typeof(RectTransform), typeof(Image));
            latar.transform.SetParent(objek.transform, false);
            RectTransform rtLatar = latar.GetComponent<RectTransform>();
            rtLatar.anchorMin = new Vector2(0f, 0.25f);
            rtLatar.anchorMax = new Vector2(1f, 0.75f);
            rtLatar.offsetMin = Vector2.zero;
            rtLatar.offsetMax = Vector2.zero;
            latar.GetComponent<Image>().color = WarnaBingkai;

            GameObject areaIsian = new GameObject("AreaIsian", typeof(RectTransform));
            areaIsian.transform.SetParent(objek.transform, false);
            RectTransform rtAreaIsian = areaIsian.GetComponent<RectTransform>();
            rtAreaIsian.anchorMin = new Vector2(0f, 0.25f);
            rtAreaIsian.anchorMax = new Vector2(1f, 0.75f);
            rtAreaIsian.offsetMin = Vector2.zero;
            rtAreaIsian.offsetMax = Vector2.zero;

            GameObject isian = new GameObject("Isian", typeof(RectTransform), typeof(Image));
            isian.transform.SetParent(areaIsian.transform, false);
            RectTransform rtIsian = isian.GetComponent<RectTransform>();
            rtIsian.sizeDelta = Vector2.zero;
            isian.GetComponent<Image>().color = WarnaOker;

            GameObject areaPegangan = new GameObject("AreaPegangan", typeof(RectTransform));
            areaPegangan.transform.SetParent(objek.transform, false);
            RectTransform rtAreaPegangan = areaPegangan.GetComponent<RectTransform>();
            rtAreaPegangan.anchorMin = Vector2.zero;
            rtAreaPegangan.anchorMax = Vector2.one;
            rtAreaPegangan.offsetMin = new Vector2(12f, 0f);
            rtAreaPegangan.offsetMax = new Vector2(-12f, 0f);

            GameObject pegangan = new GameObject("Pegangan", typeof(RectTransform), typeof(Image));
            pegangan.transform.SetParent(areaPegangan.transform, false);
            RectTransform rtPegangan = pegangan.GetComponent<RectTransform>();
            rtPegangan.sizeDelta = new Vector2(28f, 36f);
            pegangan.GetComponent<Image>().color = WarnaKrem;

            Slider penggeser = objek.GetComponent<Slider>();
            penggeser.fillRect = rtIsian;
            penggeser.handleRect = rtPegangan;
            penggeser.targetGraphic = pegangan.GetComponent<Image>();
            penggeser.minValue = 0f;
            penggeser.maxValue = 1f;
            penggeser.value = nilaiAwal;
            return penggeser;
        }

        private static TMP_FontAsset AmbilHurufTmpAman()
        {
            try
            {
                if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
                {
                    return TMP_Settings.defaultFontAsset;
                }
            }
            catch
            {
                // Abaikan bila TMP Essential Resources belum diimpor
            }

            string[] daftarGuid = AssetDatabase.FindAssets("t:TMP_FontAsset");
            if (daftarGuid != null && daftarGuid.Length > 0)
            {
                string jalur = AssetDatabase.GUIDToAssetPath(daftarGuid[0]);
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(jalur);
            }

            return null;
        }

        private static Sprite MuatGambar(string nama)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{FolderGambar}/{nama}.png");
        }

        private static AudioClip MuatSuara(string nama)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{FolderSuara}/{nama}.wav");
        }

        private static void AturBidangSerial(UnityEngine.Object sasaran, string namaBidang, UnityEngine.Object nilai)
        {
            SerializedObject objekSerial = new SerializedObject(sasaran);
            SerializedProperty properti = objekSerial.FindProperty(namaBidang);
            if (properti != null)
            {
                properti.objectReferenceValue = nilai;
                objekSerial.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning($"[PembangunRetroGridBreaker] Bidang '{namaBidang}' tidak ditemukan pada {sasaran.GetType().Name}.");
            }
        }

        private static void AturBidangSerial(UnityEngine.Object sasaran, string namaBidang, bool nilai)
        {
            SerializedObject objekSerial = new SerializedObject(sasaran);
            SerializedProperty properti = objekSerial.FindProperty(namaBidang);
            if (properti != null)
            {
                properti.boolValue = nilai;
                objekSerial.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AturBidangSerial(UnityEngine.Object sasaran, string namaBidang, int nilai)
        {
            SerializedObject objekSerial = new SerializedObject(sasaran);
            SerializedProperty properti = objekSerial.FindProperty(namaBidang);
            if (properti != null)
            {
                properti.intValue = nilai;
                objekSerial.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AturBidangSerial(UnityEngine.Object sasaran, string namaBidang, float nilai)
        {
            SerializedObject objekSerial = new SerializedObject(sasaran);
            SerializedProperty properti = objekSerial.FindProperty(namaBidang);
            if (properti != null)
            {
                properti.floatValue = nilai;
                objekSerial.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AturBidangSerial(UnityEngine.Object sasaran, string namaBidang, KonfigurasiTingkat[] daftar)
        {
            SerializedObject objekSerial = new SerializedObject(sasaran);
            SerializedProperty properti = objekSerial.FindProperty(namaBidang);
            if (properti != null && properti.isArray)
            {
                properti.arraySize = daftar.Length;
                for (int i = 0; i < daftar.Length; i++)
                {
                    properti.GetArrayElementAtIndex(i).objectReferenceValue = daftar[i];
                }
                objekSerial.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Color UbahHex(string kodeHex)
        {
            return ColorUtility.TryParseHtmlString(kodeHex, out Color warna) ? warna : Color.white;
        }

        private static Color UbahKecerahan(Color warna, float faktor)
        {
            return new Color(
                Mathf.Clamp01(warna.r * faktor),
                Mathf.Clamp01(warna.g * faktor),
                Mathf.Clamp01(warna.b * faktor),
                warna.a
            );
        }
    }
}
#endif
