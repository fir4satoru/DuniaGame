using UnityEngine;

namespace RetroGridBreaker.Inti
{
    // [KEYWORD: PENGELOLA_SUARA_CORE]
    // Pengendali Audio Terpusat (Audio Manager):
    // Mengatur pemutaran musik latar (BGM) Menu Utama & Permainan serta 12 efek suara (SFX) interaksi game.
    // Menyimpan preferensi volume secara permanen via PlayerPrefs dan bertahan lintas scene via DontDestroyOnLoad.
    // Menjadi rujukan bagi PengelolaPermainan, PengelolaAntarmuka, dan PengendaliBola melalui "PengelolaSuara.Instansi".
    public class PengelolaSuara : MonoBehaviour
    {
        // [KEYWORD: KUNCI_PLAYERPREFS_AUDIO]
        // Nama kunci penyimpanan lokal PlayerPrefs untuk volume musik latar dan efek suara.
        private const string KunciVolumeMusik = "RGB_Volume_Musik";
        private const string KunciVolumeEfek = "RGB_Volume_Efek";

        // [KEYWORD: PENGELOLA_SUARA_SINGLETON]
        // Referensi statis Singleton agar seluruh skrip dapat memutar suara lewat "PengelolaSuara.Instansi".
        public static PengelolaSuara Instansi { get; private set; }

        [Header("Sumber Suara")]
        // [KEYWORD: AUDIO_SOURCES]
        // Komponen AudioSource khusus musik latar (looping terus-menerus).
        [SerializeField] private AudioSource sumberMusik;
        // Komponen AudioSource khusus efek suara singkat (memakai PlayOneShot agar efek dapat bertumpuk).
        [SerializeField] private AudioSource sumberEfek;

        [Header("Musik Latar")]
        // [KEYWORD: KLIP_BGM]
        // Klip musik latar santai untuk Menu Utama (Musik_MenuUtama.wav).
        [SerializeField] private AudioClip musikMenuUtama;
        // Klip musik latar cepat untuk sesi Permainan aktif (Musik_Permainan.wav).
        [SerializeField] private AudioClip musikPermainan;

        [Header("Efek Suara")]
        // [KEYWORD: KLIP_SFX]
        // Kumpulan 12 klip efek suara retro untuk pantulan, pecah balok, penguat, nyawa, menang/kalah, dan tombol UI.
        [SerializeField] private AudioClip efekPantulPemukul;
        [SerializeField] private AudioClip efekPantulDinding;
        [SerializeField] private AudioClip efekBalokHancur;
        [SerializeField] private AudioClip efekBalokBonus;
        [SerializeField] private AudioClip efekAmbilPenguat;
        [SerializeField] private AudioClip efekBolaKembarTiga;
        [SerializeField] private AudioClip efekAktifPelindung;
        [SerializeField] private AudioClip efekPantulPelindung;
        [SerializeField] private AudioClip efekKehilanganNyawa;
        [SerializeField] private AudioClip efekMenangTingkat;
        [SerializeField] private AudioClip efekPermainanBerakhir;
        [SerializeField] private AudioClip efekKlikTombol;

        [Header("Volume Bawaan")]
        // [KEYWORD: VOLUME_BAWAAN]
        // Nilai volume awal jika pemain belum pernah mengubah slider di menu Pengaturan.
        [Range(0f, 1f)] [SerializeField] private float volumeMusikBawaan = 0.55f;
        [Range(0f, 1f)] [SerializeField] private float volumeEfekBawaan = 0.85f;

        // Properti baca-saja untuk menyelaraskan posisi slider UI di PengelolaAntarmuka.
        public float VolumeMusik { get; private set; }
        public float VolumeEfek { get; private set; }

        // [KEYWORD: AUDIO_AWAKE_SINGLETON]
        // Inisialisasi Singleton:
        // 1. Menghancurkan duplikat jika sudah ada PengelolaSuara aktif.
        // 2. Memanggil DontDestroyOnLoad(gameObject) agar objek suara tetap hidup saat pindah scene.
        // 3. Menyiapkan AudioSource dan memuat volume tersimpan dari PlayerPrefs.
        private void Awake()
        {
            if (Instansi != null && Instansi != this)
            {
                Destroy(gameObject);
                return;
            }

            Instansi = this;
            DontDestroyOnLoad(gameObject);

            PastikanSumberSuara();
            MuatPengaturanVolume();
        }

        // [KEYWORD: PASTIKAN_AUDIO_SOURCE]
        // Menjamin sumberMusik (loop = true) dan sumberEfek (loop = false) siap pakai dalam mode 2D (spatialBlend = 0f).
        private void PastikanSumberSuara()
        {
            if (sumberMusik == null)
            {
                sumberMusik = gameObject.AddComponent<AudioSource>();
            }
            sumberMusik.loop = true;
            sumberMusik.playOnAwake = false;
            sumberMusik.spatialBlend = 0f;

            if (sumberEfek == null)
            {
                sumberEfek = gameObject.AddComponent<AudioSource>();
            }
            sumberEfek.loop = false;
            sumberEfek.playOnAwake = false;
            sumberEfek.spatialBlend = 0f;
        }

        // [KEYWORD: MUAT_VOLUME_PLAYERPREFS]
        // Membaca volume musik dan efek dari PlayerPrefs.GetFloat lalu membatasinya dengan Mathf.Clamp01 (rentang 0..1).
        private void MuatPengaturanVolume()
        {
            VolumeMusik = Mathf.Clamp01(PlayerPrefs.GetFloat(KunciVolumeMusik, volumeMusikBawaan));
            VolumeEfek = Mathf.Clamp01(PlayerPrefs.GetFloat(KunciVolumeEfek, volumeEfekBawaan));
            TerapkanVolume();
        }

        // [KEYWORD: TERAPKAN_VOLUME]
        // Menyalin nilai VolumeMusik dan VolumeEfek langsung ke properti .volume milik masing-masing AudioSource.
        private void TerapkanVolume()
        {
            if (sumberMusik != null)
            {
                sumberMusik.volume = VolumeMusik;
            }
            if (sumberEfek != null)
            {
                sumberEfek.volume = VolumeEfek;
            }
        }

        // [KEYWORD: ATUR_VOLUME_MUSIK]
        // Dipanggil oleh slider Volume Musik di PengelolaAntarmuka:
        // Membatasi nilai dengan Mathf.Clamp01 (0..1), menerapkan langsung ke sumberMusik, dan menyimpannya via PlayerPrefs.Save().
        public void AturVolumeMusik(float nilai)
        {
            VolumeMusik = Mathf.Clamp01(nilai);
            TerapkanVolume();
            PlayerPrefs.SetFloat(KunciVolumeMusik, VolumeMusik);
            PlayerPrefs.Save();
        }

        // [KEYWORD: ATUR_VOLUME_EFEK]
        // Dipanggil oleh slider Volume Efek Suara di PengelolaAntarmuka:
        // Membatasi nilai dengan Mathf.Clamp01 (0..1), menerapkan langsung ke sumberEfek, dan menyimpannya via PlayerPrefs.Save().
        public void AturVolumeEfek(float nilai)
        {
            VolumeEfek = Mathf.Clamp01(nilai);
            TerapkanVolume();
            PlayerPrefs.SetFloat(KunciVolumeEfek, VolumeEfek);
            PlayerPrefs.Save();
        }

        // [KEYWORD: KONTROL_BGM]
        // Memutar musik latar Menu Utama, Permainan, atau menghentikan musik (dipanggil saat keluar ke Hub A.T.E.S ARCADE).
        public void PutarMusikMenuUtama()
        {
            PutarKlipMusik(musikMenuUtama);
        }

        public void PutarMusikPermainan()
        {
            PutarKlipMusik(musikPermainan);
        }

        public void HentikanMusik()
        {
            if (sumberMusik != null && sumberMusik.isPlaying)
            {
                sumberMusik.Stop();
            }
        }

        // [KEYWORD: GANTI_KLIP_BGM_AMAN]
        // Mengganti klip musik latar hanya jika berbeda dari klip yang sedang berputar agar musik tidak terputus/mengulang sendiri.
        private void PutarKlipMusik(AudioClip klip)
        {
            if (sumberMusik == null || klip == null)
            {
                return;
            }

            if (sumberMusik.clip == klip && sumberMusik.isPlaying)
            {
                sumberMusik.volume = VolumeMusik;
                return;
            }

            sumberMusik.clip = klip;
            sumberMusik.volume = VolumeMusik;
            sumberMusik.loop = true;
            sumberMusik.Play();
        }

        // [KEYWORD: PUTAR_SFX_ONESHOT]
        // Memutar klip efek suara dengan AudioSource.PlayOneShot (memungkinkan beberapa SFX berbunyi bersamaan).
        // skalaVolume dibatasi dengan Mathf.Clamp01 agar tidak melebihi batas aman 0..1.
        private void PutarEfek(AudioClip klip, float skalaVolume = 1f)
        {
            if (sumberEfek == null || klip == null || VolumeEfek <= 0.001f)
            {
                return;
            }

            sumberEfek.PlayOneShot(klip, Mathf.Clamp01(skalaVolume));
        }

        // [KEYWORD: API_EFEK_SUARA]
        // Fungsi pemanggil cepat untuk masing-masing efek suara yang dipakai oleh skrip Gameplay dan UI.
        public void PutarPantulPemukul() => PutarEfek(efekPantulPemukul, 0.9f);
        public void PutarPantulDinding() => PutarEfek(efekPantulDinding, 0.7f);
        public void PutarBalokHancur() => PutarEfek(efekBalokHancur, 0.85f);
        public void PutarBalokBonus() => PutarEfek(efekBalokBonus, 1.0f);
        public void PutarAmbilPenguat() => PutarEfek(efekAmbilPenguat, 0.95f);
        public void PutarBolaKembarTiga() => PutarEfek(efekBolaKembarTiga, 1.0f);
        public void PutarAktifPelindung() => PutarEfek(efekAktifPelindung, 0.95f);
        public void PutarPantulPelindung() => PutarEfek(efekPantulPelindung, 0.9f);
        public void PutarKehilanganNyawa() => PutarEfek(efekKehilanganNyawa, 1.0f);
        public void PutarMenangTingkat() => PutarEfek(efekMenangTingkat, 1.0f);
        public void PutarPermainanBerakhir() => PutarEfek(efekPermainanBerakhir, 1.0f);
        public void PutarKlikTombol() => PutarEfek(efekKlikTombol, 0.75f);
    }
}
