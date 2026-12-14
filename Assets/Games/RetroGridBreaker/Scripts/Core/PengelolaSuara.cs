using UnityEngine;

namespace RetroGridBreaker.Inti
{
    /// <summary>
    /// Mengelola musik latar menu dan permainan serta seluruh efek suara secara terpusat.
    /// Bertahan lintas adegan dan menyimpan preferensi volume ke penyimpanan lokal.
    /// </summary>
    public class PengelolaSuara : MonoBehaviour
    {
        private const string KunciVolumeMusik = "RGB_Volume_Musik";
        private const string KunciVolumeEfek = "RGB_Volume_Efek";

        public static PengelolaSuara Instansi { get; private set; }

        [Header("Sumber Suara")]
        [SerializeField] private AudioSource sumberMusik;
        [SerializeField] private AudioSource sumberEfek;

        [Header("Musik Latar")]
        [SerializeField] private AudioClip musikMenuUtama;
        [SerializeField] private AudioClip musikPermainan;

        [Header("Efek Suara")]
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
        [Range(0f, 1f)] [SerializeField] private float volumeMusikBawaan = 0.55f;
        [Range(0f, 1f)] [SerializeField] private float volumeEfekBawaan = 0.85f;

        public float VolumeMusik { get; private set; }
        public float VolumeEfek { get; private set; }

        private void Awake()
        {
            // Pastikan hanya ada satu pengelola suara aktif lintas adegan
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

        // Memastikan AudioSource untuk musik latar dan efek suara sudah siap dipakai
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

        /// <summary>
        /// Memuat nilai volume tersimpan dan langsung menerapkannya ke sumber suara.
        /// </summary>
        private void MuatPengaturanVolume()
        {
            VolumeMusik = Mathf.Clamp01(PlayerPrefs.GetFloat(KunciVolumeMusik, volumeMusikBawaan));
            VolumeEfek = Mathf.Clamp01(PlayerPrefs.GetFloat(KunciVolumeEfek, volumeEfekBawaan));
            TerapkanVolume();
        }

        // Menerapkan nilai volume terbaru ke kedua AudioSource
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

        /// <summary>
        /// Mengatur volume musik latar dan menyimpannya ke preferensi lokal.
        /// </summary>
        public void AturVolumeMusik(float nilai)
        {
            VolumeMusik = Mathf.Clamp01(nilai);
            TerapkanVolume();
            PlayerPrefs.SetFloat(KunciVolumeMusik, VolumeMusik);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Mengatur volume efek suara dan menyimpannya ke preferensi lokal.
        /// </summary>
        public void AturVolumeEfek(float nilai)
        {
            VolumeEfek = Mathf.Clamp01(nilai);
            TerapkanVolume();
            PlayerPrefs.SetFloat(KunciVolumeEfek, VolumeEfek);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Memutar musik latar Menu Utama tanpa mengulang bila lagu yang sama sudah berjalan.
        /// </summary>
        public void PutarMusikMenuUtama()
        {
            PutarKlipMusik(musikMenuUtama);
        }

        /// <summary>
        /// Memutar musik latar Permainan tanpa mengulang bila lagu yang sama sudah berjalan.
        /// </summary>
        public void PutarMusikPermainan()
        {
            PutarKlipMusik(musikPermainan);
        }

        /// <summary>
        /// Menghentikan musik latar yang sedang diputar.
        /// </summary>
        public void HentikanMusik()
        {
            if (sumberMusik != null && sumberMusik.isPlaying)
            {
                sumberMusik.Stop();
            }
        }

        // Memutar lagu baru jika berbeda dari lagu yang sedang berjalan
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

        // Memutar efek suara singkat satu kali tanpa memotong efek lain
        private void PutarEfek(AudioClip klip, float skalaVolume = 1f)
        {
            if (sumberEfek == null || klip == null || VolumeEfek <= 0.001f)
            {
                return;
            }

            sumberEfek.PlayOneShot(klip, Mathf.Clamp01(skalaVolume));
        }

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
