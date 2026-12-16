using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Kondisi menang dan kalah di scene permainan.
//  - Menang : angka bendera (BarLevel) mencapai target sebelum waktu habis.
//  - Kalah  : bar waktu (BarWaktu) habis sebelum target tercapai.
// Saat level berakhir, permainan berhenti dan panel hasil muncul.
// Dipasang otomatis oleh Tools > Pasang Layar Menang dan Kalah.
public class HasilLevel : MonoBehaviour
{
    [Header("Panel")]
    public GameObject panelMenang;
    public GameObject panelKalah;

    [Header("Panel menang")]
    public Image[] bintangMenang = new Image[3];   // kiri, tengah, kanan
    public TMP_Text progresMenang;                 // contoh: 20 / 20
    public TMP_Text koinMenang;                    // contoh: +120
    public Button menangRumah;
    public Button menangUlangi;
    public Button menangLanjut;

    [Header("Panel kalah")]
    public TMP_Text progresKalah;
    public TMP_Text koinKalah;
    public Button kalahRumah;
    public Button kalahUlangi;

    [Header("Gambar bintang")]
    public Sprite bintangIsi;
    public Sprite bintangKosong;

    [Header("Bintang menurut sisa waktu level (0 sampai 1)")]
    [Tooltip("3 bintang: sisa waktu sebanyak ini atau lebih DAN tidak ada pesanan yang gagal")]
    [Range(0f, 1f)] public float sisaWaktuTigaBintang = 0.30f;
    [Tooltip("2 bintang: sisa waktu sebanyak ini atau lebih. Di bawahnya 1 bintang (menang).")]
    [Range(0f, 1f)] public float sisaWaktuDuaBintang = 0.12f;

    [Header("Aturan tiap level (urutan: level 1 sampai 20)")]
    public bool pakaiAturanLevel = true;
    [Tooltip("Isi 1 sampai 20 untuk mencoba level tertentu. 0 = ikuti level yang dipilih di layar Pilih Level.")]
    public int paksaLevel = 0;
    [Tooltip("Jumlah burger yang harus dibuat")]
    public int[] targetBurger;
    [Tooltip("Lama level (detik)")]
    public float[] durasiDetik;
    [Tooltip("Bahan isian paling sedikit per pesanan (di luar dua roti)")]
    public int[] isianMin;
    [Tooltip("Bahan isian paling banyak per pesanan")]
    public int[] isianMaks;
    [Tooltip("Batas sabar pelanggan untuk satu pesanan (detik)")]
    public float[] kesabaranPesanan;
    [Tooltip("Kemungkinan pesanan memakai pendamping (kentang, kola, stroberi), 0 sampai 1")]
    public float[] peluangSamping;
    [Header("Kapan ekspresi pelanggan berubah (0 sampai 1, sisa sabar)")]
    [Tooltip("Makin besar, pelanggan makin cepat kesal")]
    [Range(0f, 1f)] public float mulaiKesal = 0.66f;
    [Tooltip("Makin besar, pelanggan makin cepat marah")]
    [Range(0f, 1f)] public float mulaiMarah = 0.33f;

    // Angka di atas diperbarui otomatis di editor kalau versi aturannya naik, supaya scene yang
    // sudah tersimpan tidak tertinggal di angka lama. Setelah itu angka bebas kamu ubah.
    const int VersiAturan = 9;
    [SerializeField, HideInInspector] int versiAturanTersimpan;

    void Reset() { versiAturanTersimpan = 0; PerbaruiAturan(); }
    void OnValidate() { PerbaruiAturan(); }

    void PerbaruiAturan()
    {
        if (versiAturanTersimpan == VersiAturan) return;
        //                          hari 1 ............................ 10   11 ................................ 20
        // Hari 1 = 12 bendera (4 burger x 3 poin).
        targetBurger     = new[] { 4, 8, 9, 9, 10, 10, 11, 11, 12, 12,       13, 13, 14, 14, 15, 15, 16, 16, 17, 18 };
        // Durasi = (target x waktu pemain biasa per burger) / 0,80, jadi pemain biasa selesai dengan sisa sekitar 20%.
        // Waktu per burger = 2,4 dtk jeda tetap (hore, nampan keluar-masuk) + 0,8 membaca pesanan + klik x 0,65 dtk.
        durasiDetik      = new float[] { 30, 55, 65, 65, 75, 80, 85, 85, 95, 95,   110, 110, 120, 125, 135, 140, 150, 150, 160, 170 };
        isianMin         = new[] { 1, 1, 1, 1, 1, 2, 2, 2, 2, 2,             2, 2, 2, 3, 3, 3, 3, 3, 3, 3 };
        isianMaks        = new[] { 2, 2, 3, 3, 3, 3, 3, 3, 3, 3,             4, 4, 4, 4, 4, 4, 4, 4, 4, 4 };
        // Kesabaran per pesanan: selalu minimal sekitar 1,9x waktu pemain biasa membuat satu pesanan.
        kesabaranPesanan = new float[] { 14, 13.5f, 13, 12.5f, 12, 12, 11.5f, 11.5f, 11, 11,
                                         10.5f, 10.5f, 10, 10, 10, 9.5f, 9.5f, 9.5f, 9.5f, 9.5f };
        peluangSamping   = new float[] { 0f, 0f, 0f, 0.10f, 0.15f, 0.20f, 0.25f, 0.25f, 0.30f, 0.30f,
                                         0.35f, 0.35f, 0.40f, 0.40f, 0.45f, 0.55f, 0.60f, 0.65f, 0.70f, 0.75f };
        // Wajah pelanggan berganti tepat saat warna tabung kesabaran berganti (kuning 66%, merah 33%).
        mulaiKesal = 0.66f;
        mulaiMarah = 0.33f;
        // Bintang: 3 = sisa waktu minimal 30% dan tanpa pesanan gagal, 2 = sisa waktu minimal 12%, 1 = menang.
        sisaWaktuTigaBintang = 0.30f;
        sisaWaktuDuaBintang = 0.12f;
        versiAturanTersimpan = VersiAturan;
    }
    [Header("Waktu tampil panel")]
    public float jedaPanelMenang = 0.6f;
    public float jedaSebelumPanelKalah = 0.2f;

    [Header("Tombol jeda")]
    [Tooltip("Titik tengah tombol jeda pada layar 1920x1080: X dari kiri, Y dari atas. Bisa diubah saat Play untuk mencari tempat yang pas.")]
    public Vector2 posisiTombolJeda = new Vector2(62f, 962f);

    [Header("Pindah scene")]
    public string namaSceneMenu = "PilihLevel";

    BurgerManager manager;
    BarLevel barLevel;
    BarWaktu barWaktu;
    bool berakhir;

    void Awake()
    {
        PerbaruiAturan();      // scene lama yang masih menyimpan 10 level ikut diperbarui
        Time.timeScale = 1f;   // jaga-jaga kalau scene sebelumnya meninggalkan waktu yang terhenti
        GantiIkonBurgerDenganBendera(panelMenang);
        GantiIkonBurgerDenganBendera(panelKalah);
        if (panelMenang != null) panelMenang.SetActive(false);
        if (panelKalah != null) panelKalah.SetActive(false);
    }

    // Ikon di samping angka target (misalnya 36 / 36) adalah bendera, sama dengan di strip atas.
    static void GantiIkonBurgerDenganBendera(GameObject panel)
    {
        if (panel == null) return;
        Sprite bendera = Resources.Load<Sprite>("Hud/Ikon_Bendera");
        if (bendera == null) return;
        foreach (Image gambar in panel.GetComponentsInChildren<Image>(true))
        {
            if (gambar.gameObject.name != "Ikon_Burger") continue;
            gambar.sprite = bendera;
            gambar.preserveAspect = true;
        }
    }

    // Saat layar hasil muncul, tampilan permainan di belakangnya disembunyikan.
    void SembunyikanTampilanGame()
    {
        HudAtas hud = FindAnyObjectByType<HudAtas>(FindObjectsInactive.Include);
        if (hud != null) hud.gameObject.SetActive(false);

        TabungKesabaran tabung = FindAnyObjectByType<TabungKesabaran>(FindObjectsInactive.Include);
        if (tabung != null) tabung.gameObject.SetActive(false);

        if (manager != null) manager.SembunyikanPesanan();
    }

    void Start()
    {
        manager = FindAnyObjectByType<BurgerManager>();
        barLevel = FindAnyObjectByType<BarLevel>();
        barWaktu = FindAnyObjectByType<BarWaktu>();

        if (pakaiAturanLevel) TerapkanAturanLevel();

        if (barLevel != null) barLevel.SaatTargetTercapai += Menang;
        else Debug.LogWarning("HasilLevel: BarLevel tidak ditemukan, kondisi menang tidak aktif.");

        if (barWaktu != null) barWaktu.SaatWaktuHabis += WaktuHabis;
        else Debug.LogWarning("HasilLevel: BarWaktu tidak ditemukan, kondisi kalah tidak aktif.");

        MenuJeda.Pasang(progresMenang != null ? progresMenang.font : null, namaSceneMenu, this);

        Pasang(menangRumah, Rumah);
        Pasang(menangUlangi, Ulangi);
        Pasang(menangLanjut, Lanjut);
        Pasang(kalahRumah, Rumah);
        Pasang(kalahUlangi, Ulangi);
    }

    void OnDestroy()
    {
        if (barLevel != null) barLevel.SaatTargetTercapai -= Menang;
        if (barWaktu != null) barWaktu.SaatWaktuHabis -= WaktuHabis;
        Time.timeScale = 1f;
    }

    static void Pasang(Button tombol, UnityEngine.Events.UnityAction aksi)
    {
        if (tombol != null) tombol.onClick.AddListener(aksi);
    }

    // Sisa waktu dan jumlah pesanan gagal saat target tercapai; bintang dihitung dari saat itu.
    float sisaSaatTarget = -1f;
    int gagalSaatTarget;

    // Target tercapai: level TIDAK langsung berakhir. Pemain lanjut melayani (bonus koin) sampai waktu habis.
    void Menang()
    {
        if (berakhir || sisaSaatTarget >= 0f) return;
        sisaSaatTarget = barWaktu != null && barWaktu.durasiDetik > 0f
            ? Mathf.Clamp01(barWaktu.SisaWaktu / barWaktu.durasiDetik) : 0f;
        gagalSaatTarget = manager != null ? manager.PesananGagal : 0;
        Suara.Target();
        if (manager != null) manager.Pesan("Target tercapai! Lanjut cari bonus koin");
    }

    // Waktu habis: menang kalau target sudah tercapai, kalau belum kalah.
    void WaktuHabis()
    {
        if (berakhir) return;
        berakhir = true;
        StartCoroutine(Tampilkan(RasioTarget() >= batasMenang));
    }

    // Aturan bintang menurut persen target saat waktu habis:
    // di bawah 50% kalah, 50% satu bintang, 70% dua bintang, target terpenuhi tiga bintang.
    public float batasMenang = 0.5f;
    public float batasDuaBintang = 0.7f;

    float RasioTarget()
    {
        if (barLevel == null || barLevel.target <= 0) return 0f;
        return (float)barLevel.Total / barLevel.target;
    }

    IEnumerator Tampilkan(bool menang)
    {
        // Hentikan hitungan waktu (bintang tidak berkurang). Saat menang, koin terakhir masih bisa diambil
        // dulu: tunggu sebentar sampai koin diambil, paling lama 4 detik.
        if (barWaktu != null) barWaktu.Jeda();
        Suara.HentikanMusik();   // layar menang atau kalah punya bunyinya sendiri
        if (menang && manager != null)
        {
            manager.MulaiPenutupan();
            float t = 0f;
            yield return new WaitForSeconds(0.3f);
            while (KoinJatuh.AdaKoinDiMeja && t < 4f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.9f);   // koin terbang ke papan
        }
        if (manager != null) manager.AkhiriPermainan();

        yield return new WaitForSeconds(menang ? jedaPanelMenang : jedaSebelumPanelKalah);

        SembunyikanTampilanGame();

        int progres = barLevel != null ? barLevel.Progres : 0;
        int target = barLevel != null ? barLevel.target : 0;
        int koin = manager != null ? manager.Koin : 0;
        string teksProgres = progres + " / " + target;

        if (menang)
        {
            int bintang = HitungBintang();
            int nomor = DataLevel.LevelDipilih;
            DataLevel.LevelSelesai(nomor, bintang, koin);

            for (int i = 0; i < bintangMenang.Length; i++)
            {
                if (bintangMenang[i] == null) continue;
                bintangMenang[i].sprite = i < bintang ? bintangIsi : bintangKosong;
            }
            if (progresMenang != null) progresMenang.text = teksProgres;
            if (koinMenang != null) koinMenang.text = "+" + koin;
            if (menangLanjut != null) menangLanjut.gameObject.SetActive(nomor < DataLevel.JumlahLevel);

            // Layar menang beranimasi; panel lama hanya dipakai kalau gambarnya tidak lengkap.
            bool beranimasi = LayarMenang.Tampil(progres, target, koin, bintang,
                progresMenang != null ? progresMenang.font : null,
                bintangIsi, bintangKosong, GambarPanel(panelMenang, "Pita_Judul"),
                GambarPanel(panelMenang, "Tombol_Rumah"), GambarPanel(panelMenang, "Tombol_Ulangi"),
                GambarPanel(panelMenang, "Tombol_Lanjut"),
                Rumah, Ulangi, nomor < DataLevel.JumlahLevel ? (UnityEngine.Events.UnityAction)Lanjut : null);
            if (!beranimasi && panelMenang != null) panelMenang.SetActive(true);
        }
        else
        {
            // Kalah: koin yang sudah diambil tetap masuk ke saldo.
            DataLevel.LevelGagal(koin);
            if (progresKalah != null) progresKalah.text = teksProgres;
            if (koinKalah != null) koinKalah.text = "+" + koin;

            // Layar kalah beranimasi; panel lama hanya dipakai kalau gambarnya tidak lengkap.
            bool beranimasi = LayarKalah.Tampil(progres, target, koin,
                progresKalah != null ? progresKalah.font : null,
                GambarPanel(panelKalah, "Jam_Weker"), GambarPanel(panelKalah, "Pita_Judul"), GambarPanel(panelKalah, "Tombol_Rumah"),
                Ulangi, Rumah, bintangKosong);
            if (!beranimasi && panelKalah != null) panelKalah.SetActive(true);
        }

        Time.timeScale = 0f;   // permainan berhenti, tombol panel tetap bisa ditekan
    }

    // Meminjam gambar dari panel hasil yang sudah ada di scene.
    static Sprite GambarPanel(GameObject panel, string nama)
    {
        if (panel == null) return null;
        foreach (Image img in panel.GetComponentsInChildren<Image>(true))
            if (img.name == nama) return img.sprite;
        return null;
    }

    // Bintang menurut sisa waktu level.
    int HitungBintang()
    {
        // Hari 1 sampai 5 ramah pemain baru: menang = 3 bintang.
        int nomor = Mathf.Clamp(paksaLevel > 0 ? paksaLevel : DataLevel.LevelDipilih, 1, DataLevel.JumlahLevel);
        if (nomor <= 5) return 3;
        float rasio = RasioTarget();
        if (rasio >= 1f) return 3;
        if (rasio >= batasDuaBintang) return 2;
        return 1;
    }

    // Memasang target, lama level, jumlah isian, dan kesabaran pelanggan sesuai nomor level.
    void TerapkanAturanLevel()
    {
        int nomor = Mathf.Clamp(paksaLevel > 0 ? paksaLevel : DataLevel.LevelDipilih, 1, DataLevel.JumlahLevel);

        int target = Ambil(targetBurger, nomor, 7);
        float durasi = Ambil(durasiDetik, nomor, 60f);

        if (barLevel != null) barLevel.AturTarget(target);
        if (barWaktu != null) barWaktu.AturDurasi(durasi);
        if (manager != null)
        {
            manager.AturSamping(Ambil(peluangSamping, nomor, 0f));
            manager.AturMenu(nomor);   // menu yang belum terbuka dikunci
            manager.AturPesanan(Ambil(isianMin, nomor, 1), Ambil(isianMaks, nomor, 4));
        }

        TabungKesabaran tabung = FindAnyObjectByType<TabungKesabaran>();
        if (tabung != null)
        {
            tabung.detikPerPesanan = Ambil(kesabaranPesanan, nomor, 14f);
            tabung.batasKuning = mulaiKesal;
            tabung.batasMerah = mulaiMarah;
        }

        foreach (EkspresiPelanggan e in FindObjectsByType<EkspresiPelanggan>(FindObjectsSortMode.None))
        {
            e.batasKesal = mulaiKesal;
            e.batasMarah = mulaiMarah;
        }

        Debug.Log("HasilLevel: level " + nomor + " | target " + target + " burger dalam " + durasi + " detik");
    }

    static T Ambil<T>(T[] larik, int nomor, T cadangan)
    {
        if (larik == null || larik.Length == 0) return cadangan;
        return larik[Mathf.Clamp(nomor - 1, 0, larik.Length - 1)];
    }

    void Rumah()
    {
        Time.timeScale = 1f;
        if (!string.IsNullOrEmpty(namaSceneMenu) && Application.CanStreamedLevelBeLoaded(namaSceneMenu))
            SceneManager.LoadScene(namaSceneMenu);
        else
            Debug.LogWarning("HasilLevel: scene \"" + namaSceneMenu + "\" belum ada di Build Settings, jadi level dimuat ulang.");

        if (string.IsNullOrEmpty(namaSceneMenu) || !Application.CanStreamedLevelBeLoaded(namaSceneMenu))
            MuatUlang();
    }

    void Ulangi()
    {
        Time.timeScale = 1f;
        MuatUlang();
    }

    void Lanjut()
    {
        Time.timeScale = 1f;
        DataLevel.LevelDipilih = Mathf.Min(DataLevel.LevelDipilih + 1, DataLevel.JumlahLevel);
        MuatUlang();
    }

    static void MuatUlang()
    {
        Scene aktif = SceneManager.GetActiveScene();
        if (Application.CanStreamedLevelBeLoaded(aktif.name))
            SceneManager.LoadScene(aktif.name);
        else
            Debug.LogWarning("HasilLevel: scene \"" + aktif.name + "\" belum ada di Build Settings. Jalankan Tools > Pasang Layar Menang dan Kalah.");
    }
}
