using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu utama. Dipasang otomatis oleh Tools > Buat Lobi.
public class Lobi : MonoBehaviour
{
    [Header("Tombol di kertas menu (urut: Main, Pengaturan, Kredit, Keluar)")]
    public Button[] tombolMenu = new Button[4];

    [Header("Sorotan kuning dan centang")]
    public RectTransform sorotan;
    public RectTransform centang;
    public Vector2 jarakBaris = new Vector2(-8f, -91.7f);

    [Header("Kertas menu")]
    public RectTransform kertas;
    public RectTransform[] teksMenu = new RectTransform[4];

    [Header("Lampu dan papan pintu")]
    public Button tombolLampu;
    public Image lampuMati;
    public Button tombolPintu;
    public Image papanPintu;
    public Sprite gambarBuka;
    public Sprite gambarTutup;

    [Header("Papan tulis")]
    public Button tombolPapan;

    [Header("Jendela tips")]
    public GameObject jendelaTips;
    public TMP_Text teksTips;
    public Button tipsBerikut;
    [TextArea] public string[] tips =
    {
        "Pisahkan sampah organik (sisa makanan) dan anorganik (plastik, kaleng).",
        "Bilas botol dan kaleng sebelum dibuang ke tempat daur ulang.",
        "Kertas yang bersih bisa didaur ulang. Jangan campur dengan kertas berminyak.",
        "Sisa sayur dan kulit buah bisa dijadikan kompos.",
        "Bawa botol minum sendiri supaya sampah plastik berkurang.",
        "Ambil makanan secukupnya agar tidak ada yang terbuang."
    };

    [Header("Jendela pengaturan")]
    public GameObject jendelaPengaturan;
    public Button tombolSuara;
    public TMP_Text teksSuara;
    public Button tombolLayar;
    public TMP_Text teksLayar;

    public bool sembunyikanIsiJendela = true;

    [Header("Jendela kredit")]
    public GameObject jendelaKredit;

    [Header("Tombol tutup di semua jendela")]
    public Button[] tombolTutup;

    [Header("Pindah layar")]
    public string namaSceneMain = "PilihLevel";   // nanti diganti ke layar pilih mode

    const string KunciSuara = "suara_nyala";
    const float LamaCentang = 0.28f;
    // Titik tengah centang pada gambar (0..1), supaya ia membesar dari tempatnya sendiri.
    static readonly Vector2 PusatCentang = new Vector2(0.756f, 0.557f);

    int baris;
    int barisCentang;
    int nomorTips;
    Vector2 lajuSorotan;
    Vector2 awalCentang;
    float waktuCentang = 1f;

    // Titik kiri tulisan "Main" pada gambar (0..1); baris di bawahnya bergeser sejauh jarakBaris.
    static readonly Vector2 PusatTeks = new Vector2(0.7782f, 0.547f);
    const float LamaTurun = 0.65f;
    readonly Vector2[] awalTeks = new Vector2[4];
    readonly float[] maju = new float[4];
    Vector2 awalKertas;
    float waktuKertas;
    const float LamaBalik = 0.3f;
    float waktuBalik = 1f;
    bool tokoTutup;
    bool lampuPadam;
    AudioSource suara;
    AudioClip bunyiTik;

    // Tips pilah sampah yang dipakai. Disimpan di kode (bukan di scene) supaya daftar lama di scene tidak menimpanya.
    static readonly string[] TipsBaru =
    {
        "Kertas bungkus burger yang berminyak tidak bisa didaur ulang. Buang ke sampah biasa.",
        "Sisa sayur, roti, dan kulit buah masuk sampah organik. Bisa dijadikan kompos.",
        "Minyak goreng bekas jangan dibuang ke saluran air. Tampung dulu dalam botol.",
        "Plastik, kaleng, dan botol masuk anorganik. Bilas dulu supaya bersih.",
        "Lepas tutup dan label botol sebelum dibuang, karena bahannya berbeda.",
        "Baterai dan lampu bekas termasuk sampah berbahaya. Jangan dicampur dengan sampah lain.",
        "Ambil makanan secukupnya. Makanan sisa yang menumpuk di TPA menghasilkan gas yang merusak udara.",
        "Bawa botol minum dan tas sendiri supaya sampah plastik berkurang."
    };

    void Start()
    {
        tips = TipsBaru;
        if (centang != null)
        {
            awalCentang = Vector2.Scale(PusatCentang - centang.pivot, centang.rect.size);
            centang.pivot = PusatCentang;
            centang.anchoredPosition = awalCentang;
        }

        for (int i = 0; i < teksMenu.Length && i < 4; i++)
        {
            RectTransform rt = teksMenu[i];
            if (rt == null) continue;
            Vector2 pusat = PusatTeks + new Vector2(jarakBaris.x * i / 1920f, jarakBaris.y * i / 1080f);
            awalTeks[i] = Vector2.Scale(pusat - rt.pivot, rt.rect.size);
            rt.pivot = pusat;
            rt.anchoredPosition = awalTeks[i];
        }
        maju[0] = 1f;

        if (kertas != null)
        {
            awalKertas = kertas.anchoredPosition;
            kertas.anchoredPosition = awalKertas + new Vector2(0f, 1200f);
        }

        suara = gameObject.AddComponent<AudioSource>();
        suara.playOnAwake = false;
        bunyiTik = BuatTik();

        if (tombolLampu != null) tombolLampu.onClick.AddListener(GantiLampu);
        if (tombolPintu != null) tombolPintu.onClick.AddListener(BalikPapan);
        if (lampuMati != null) lampuMati.color = new Color(1f, 1f, 1f, 0f);

        for (int i = 0; i < tombolMenu.Length; i++)
        {
            if (tombolMenu[i] == null) continue;
            int nomor = i;
            tombolMenu[i].onClick.AddListener(() => { Suara.Klik(); PilihMenu(nomor); });
            BarisMenu b = tombolMenu[i].GetComponent<BarisMenu>();
            if (b != null) b.saatDisorot = () => baris = nomor;
        }

        if (tombolPapan != null) tombolPapan.onClick.AddListener(() => { Suara.Klik(); BukaTips(); });
        if (tipsBerikut != null) tipsBerikut.onClick.AddListener(() => { Suara.Klik(); TipsSelanjutnya(); });
        if (tombolSuara != null) tombolSuara.onClick.AddListener(() => { Suara.Klik(); GantiSuara(); });
        if (tombolLayar != null) tombolLayar.onClick.AddListener(() => { Suara.Klik(); GantiLayar(); });
        foreach (Button t in tombolTutup)
            if (t != null) t.onClick.AddListener(() => { Suara.Klik(); TutupJendela(); });

        // Di browser game tidak bisa ditutup dari dalam, jadi baris "Keluar" disembunyikan khusus versi web.
        if (Application.platform == RuntimePlatform.WebGLPlayer) SembunyikanKeluar();

        // Pengaturan suara sekarang berupa dua slider (efek dan musik). Tombol nyala/mati lama tidak dipakai lagi,
        // jadi suara selalu dinyalakan supaya tidak terjebak dalam keadaan bisu.
        if (jendelaPengaturan != null)
        {
            PlayerPrefs.SetInt(KunciSuara, 1);
            AudioListener.volume = 1f;
            PengaturanSuara.Pasang(jendelaPengaturan, teksSuara != null ? teksSuara.font : null);
        }
        else AudioListener.volume = PlayerPrefs.GetInt(KunciSuara, 1);

        // Isi jendela Kredit (nama pembuat) dibuat lewat kode.
        if (jendelaKredit != null) KreditTim.Pasang(jendelaKredit, teksSuara != null ? teksSuara.font : null);

        // Sementara isi pengaturan dan kredit disembunyikan (gambar akhirnya belum ada).
        // Judul dan tombol TUTUP tetap. Ubah ke false untuk memunculkannya lagi.
        if (sembunyikanIsiJendela)
        {
            if (tombolSuara != null) tombolSuara.gameObject.SetActive(false);
            if (tombolLayar != null) tombolLayar.gameObject.SetActive(false);
            // Tips sekarang sudah ada isinya, jadi teks dan tombol LAGI tidak disembunyikan lagi.
            if (jendelaKredit != null)
                foreach (Transform t in jendelaKredit.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Teks_Kredit") t.gameObject.SetActive(false);
        }

        TutupJendela();
        TulisPengaturan();
    }

    // Sorotan meluncur halus; centang muncul membal di kotak yang sedang ditunjuk.
    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);   // frame yang tersendat tidak bikin lompat

        if (sorotan != null)
            sorotan.anchoredPosition = Vector2.SmoothDamp(sorotan.anchoredPosition, jarakBaris * baris,
                                                          ref lajuSorotan, 0.1f, Mathf.Infinity, dt);
        GerakkanKertas(dt);
        GerakkanTulisan(dt);
        GerakkanLampuDanPapan(dt);

        if (centang == null) return;

        if (barisCentang != baris)
        {
            barisCentang = baris;
            waktuCentang = 0f;
            centang.anchoredPosition = awalCentang + jarakBaris * baris;
            Bunyikan(bunyiTik);
        }

        waktuCentang = Mathf.Min(1f, waktuCentang + dt / LamaCentang);
        float u = waktuCentang - 1f;
        float besar = 1f + u * u * (2.7f * u + 1.7f);   // membesar, sedikit lewat, lalu pas
        centang.localScale = new Vector3(besar, besar, 1f);
    }

    // Kertas turun dari atas, lalu bergoyang seperti baru ditempel.
    void GerakkanKertas(float dt)
    {
        if (kertas == null) return;
        waktuKertas += dt;
        float u = Mathf.Clamp01(waktuKertas / LamaTurun) - 1f;
        float turun = 1f + u * u * (2f * u + 1f);
        kertas.anchoredPosition = awalKertas + new Vector2(0f, (1f - turun) * 1200f);

        float s = waktuKertas - 0.4f;
        float sudut = 0f;
        if (s > 0f)
            sudut = 2.2f * Mathf.Sin(s * 8f) * Mathf.Exp(-2.2f * s)       // goyangan setelah mendarat
                  + 0.25f * Mathf.Sin(s * 1.4f) * Mathf.Clamp01(s / 3f);  // ayunan pelan seterusnya
        kertas.localRotation = Quaternion.Euler(0f, 0f, sudut);
    }

    // Tulisan menu yang ditunjuk membesar dan maju sedikit.
    void GerakkanTulisan(float dt)
    {
        Vector2 arah = new Vector2(0.996f, -0.087f);   // searah kemiringan kertas
        for (int i = 0; i < teksMenu.Length && i < 4; i++)
        {
            if (teksMenu[i] == null) continue;
            maju[i] = Mathf.Lerp(maju[i], i == baris ? 1f : 0f, 1f - Mathf.Exp(-16f * dt));
            teksMenu[i].anchoredPosition = awalTeks[i] + arah * (14f * maju[i]);
            float besar = 1f + 0.09f * maju[i];
            teksMenu[i].localScale = new Vector3(besar, besar, 1f);
        }
    }

    void GerakkanLampuDanPapan(float dt)
    {
        if (lampuMati != null)
        {
            float a = Mathf.MoveTowards(lampuMati.color.a, lampuPadam ? 1f : 0f, dt * 6f);
            lampuMati.color = new Color(1f, 1f, 1f, a);
        }

        if (papanPintu == null || waktuBalik >= 1f) return;
        // papan menipis, ganti sisi di tengah, lalu melebar lagi
        waktuBalik = Mathf.Min(1f, waktuBalik + dt / LamaBalik);
        if (waktuBalik >= 0.5f) papanPintu.sprite = tokoTutup ? gambarTutup : gambarBuka;
        float lebar = Mathf.Abs(Mathf.Cos(waktuBalik * Mathf.PI));
        papanPintu.rectTransform.localScale = new Vector3(lebar, 1f, 1f);
    }
    void GantiLampu()
    {
        lampuPadam = !lampuPadam;
        Bunyikan(bunyiTik);
    }

    void BalikPapan()
    {
        tokoTutup = !tokoTutup;
        waktuBalik = 0f;
        Bunyikan(bunyiTik);
    }
    void Bunyikan(AudioClip klip)
    {
        if (suara != null && klip != null) suara.PlayOneShot(klip, Suara.Volume);
    }

    // Bunyi dibuat lewat kode, jadi tidak perlu file suara.
    static AudioClip BuatTik()
    {
        System.Random acak = new System.Random(7);
        return BuatKlip("tik", 0.06f, t =>
            (float)(acak.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 220f) * 0.22f +
            Mathf.Sin(2f * Mathf.PI * 1700f * t) * Mathf.Exp(-t * 130f) * 0.18f);
    }

    static AudioClip BuatKlip(string nama, float lama, System.Func<float, float> gelombang)
    {
        const int laju = 44100;
        float[] data = new float[Mathf.CeilToInt(lama * laju)];
        for (int i = 0; i < data.Length; i++) data[i] = gelombang(i / (float)laju);
        AudioClip klip = AudioClip.Create(nama, data.Length, 1, laju, false);
        klip.SetData(data, 0);
        return klip;
    }

    void PilihMenu(int nomor)
    {
        baris = nomor;
        switch (nomor)
        {
            case 0: Main(); break;
            case 1: Buka(jendelaPengaturan); break;
            case 2: Buka(jendelaKredit); break;
            case 3: Keluar(); break;
        }
    }

    void Main()
    {
        if (Application.CanStreamedLevelBeLoaded(namaSceneMain))
            SceneManager.LoadScene(namaSceneMain);
        else
            Debug.LogWarning("Lobi: scene \"" + namaSceneMain + "\" belum ada di Build Settings.");
    }

    void SembunyikanKeluar()
    {
        if (tombolMenu.Length > 3 && tombolMenu[3] != null) tombolMenu[3].gameObject.SetActive(false);
        if (teksMenu.Length > 3 && teksMenu[3] != null) teksMenu[3].gameObject.SetActive(false);

        // Empat kotak centang ada dalam satu gambar, jadi gambarnya dipotong di atas kotak keempat.
        Transform kotak = centang != null ? centang.parent.Find("Kotak") : null;
        Image gambar = kotak != null ? kotak.GetComponent<Image>() : null;
        if (gambar == null) return;
        gambar.type = Image.Type.Filled;
        gambar.fillMethod = Image.FillMethod.Vertical;
        gambar.fillOrigin = (int)Image.OriginVertical.Top;
        gambar.fillAmount = 715f / 1080f;
    }

    void Keluar()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Buka(GameObject jendela)
    {
        TutupJendela();
        if (jendela != null) jendela.SetActive(true);
    }

    void TutupJendela()
    {
        if (jendelaTips != null) jendelaTips.SetActive(false);
        if (jendelaPengaturan != null) jendelaPengaturan.SetActive(false);
        if (jendelaKredit != null) jendelaKredit.SetActive(false);
    }

    void BukaTips()
    {
        Buka(jendelaTips);
        TulisTips();
    }

    void TipsSelanjutnya()
    {
        nomorTips++;
        TulisTips();
    }

    void TulisTips()
    {
        if (teksTips != null && tips.Length > 0) teksTips.text = tips[nomorTips % tips.Length];
    }

    void GantiSuara()
    {
        int nyala = PlayerPrefs.GetInt(KunciSuara, 1) == 1 ? 0 : 1;
        PlayerPrefs.SetInt(KunciSuara, nyala);
        PlayerPrefs.Save();
        AudioListener.volume = nyala;
        TulisPengaturan();
    }

    void GantiLayar()
    {
        bool penuh = !Screen.fullScreen;
        Screen.fullScreen = penuh;
        // Screen.fullScreen baru berubah di frame berikutnya, jadi tulis dari nilai yang diminta.
        if (teksLayar != null) teksLayar.text = TulisanLayar(penuh);
    }

    void TulisPengaturan()
    {
        if (teksSuara != null) teksSuara.text = PlayerPrefs.GetInt(KunciSuara, 1) == 1 ? "SUARA: NYALA" : "SUARA: MATI";
        if (teksLayar != null) teksLayar.text = TulisanLayar(Screen.fullScreen);
    }

    static string TulisanLayar(bool penuh) { return penuh ? "LAYAR PENUH: YA" : "LAYAR PENUH: TIDAK"; }
}
