using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Panel sebelum main: nomor hari, koin, target bendera, dan tiga bantuan yang dibeli dengan koin.
// Muncul otomatis di scene permainan; game berhenti dan digelapkan sampai MULAI ditekan.
// Gambarnya ada di Assets/Resources/PanelHari (tata letak pada rancangan 1920x1080).
public class PanelHari : MonoBehaviour
{
    public static bool Terbuka { get; private set; }   // dibaca game supaya klik di belakang diabaikan

    const string SceneMenu = "PilihLevel";
    const float DetikTambahan = 15f;
    const float PengaliSabar = 1.35f;

    static readonly string[] Nama = { "Tambah Waktu", "Pelanggan Sabar", "Koin Ganda" };
    static readonly int[] BukaDiHari = { 3, 5, 8 };
    static readonly int[] Harga = { 30, 40, 50 };

    static bool sudahDaftar;

    readonly bool[] dipilih = new bool[3];
    readonly bool[] terbukaKah = new bool[3];
    readonly Image[] kotak = new Image[3];
    readonly GameObject[] centang = new GameObject[3];
    readonly RectTransform[] bantuan = new RectTransform[3];
    readonly float[] getar = new float[3];
    static readonly Dictionary<string, Sprite> gambar = new Dictionary<string, Sprite>();

    // Satu bagian isi kertas yang muncul bergantian (dan bisa bereaksi saat disentuh).
    class Bagian
    {
        public RectTransform rt;
        public CanvasGroup grup;
        public SentuhTombol sentuh;
        public float tunda;                 // detik sebelum bagian ini muncul
        public float besarSentuh = 1f;
        public float skala = 1f;
        public bool denyut;
    }

    const float GantungY = 120f;            // titik gantung kertas (tepi atas) pada rancangan
    const float LamaJatuh = 0.55f;
    const float LamaKeluar = 0.45f;
    const float Redup = 0.72f;

    readonly List<Bagian> bagian = new List<Bagian>();
    readonly float[] letupCentang = new float[3];

    HasilLevel hasil;
    TMP_FontAsset font;
    TMP_Text teksKoin;
    RectTransform kertas, gantung;
    Image gelap;
    float waktu;
    float angkaKoin;
    float waktuKeluar = -1f;                // -1 = panel belum disuruh keluar

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Otomatis()
    {
        if (!sudahDaftar)
        {
            sudahDaftar = true;
            SceneManager.sceneLoaded += (scene, mode) => Pasang();
        }
        Pasang();
    }

    static void Pasang()
    {
        Terbuka = false;
        HasilLevel h = FindAnyObjectByType<HasilLevel>();   // hanya ada di scene permainan
        if (h == null || FindAnyObjectByType<PanelHari>() != null) return;

        GameObject go = new GameObject("Panel_Hari", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas kanvas = go.GetComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 500;
        CanvasScaler skala = go.GetComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        go.AddComponent<PanelHari>().Susun(h);
    }

    void Susun(HasilLevel h)
    {
        hasil = h;
        Terbuka = true;
        Time.timeScale = 0f;
        font = h.progresMenang != null ? h.progresMenang.font : TMP_Settings.defaultFontAsset;

        int nomor = Mathf.Clamp(h.paksaLevel > 0 ? h.paksaLevel : DataLevel.LevelDipilih, 1, DataLevel.JumlahLevel);

        // latar game digelapkan
        gelap = Gambar("Gelap", transform, null, 960f, 540f, 4000f, 3000f);
        gelap.color = new Color(0.05f, 0.02f, 0.01f, 0f);
        gelap.raycastTarget = true;

        gantung = Kotak("Gantung", transform, 960f, GantungY, 0f, 0f);
        kertas = Kotak("Kertas_Hari", gantung, 960f, 540f, 1920f, 1080f);
        kertas.anchoredPosition = new Vector2(0f, GantungY - 540f);
        gantung.anchoredPosition = new Vector2(0f, 540f - GantungY + 1200f);   // mulai di atas layar
        kertas.localRotation = Quaternion.Euler(0f, 0f, 2f);
        Gambar("Kertas", kertas, Muat("Kertas"), 960f, 540f, 1920f, 1080f);

        Color merah = new Color32(0x9C, 0x1B, 0x2A, 255);
        Color tinta = new Color32(0x3A, 0x17, 0x09, 255);
        Color cokelat = new Color32(0x8A, 0x4A, 0x26, 255);

        Bagian judul = BuatBagian("Grup_Judul", 975f, 200f, 0.35f);
        Teks("Bayangan_Judul", "Hari " + nomor, 980f, 205f, 112f, new Color32(0x4E, 0x0E, 0x18, 255), judul.rt);
        Teks("Judul", "Hari " + nomor, 975f, 200f, 112f, merah, judul.rt);

        BarLevel bar = FindAnyObjectByType<BarLevel>();
        int burger = h.targetBurger != null && h.targetBurger.Length > 0
            ? h.targetBurger[Mathf.Clamp(nomor - 1, 0, h.targetBurger.Length - 1)] : 1;
        int target = burger * (bar != null ? Mathf.Max(1, bar.poinPerBurger) : 3);

        angkaKoin = DataLevel.Koin;
        teksKoin = Teks("Koin", DataLevel.Koin.ToString(), 860f, 354f, 72f, tinta, BuatBagian("Grup_Koin", 860f, 354f, 0.45f).rt);
        Teks("Target", target.ToString(), 1180f, 354f, 76f, tinta, BuatBagian("Grup_Target", 1180f, 354f, 0.5f).rt);

        int kemajuan = DataLevel.ModeCoba ? nomor : Mathf.Max(nomor, DataLevel.TerbukaSampai);
        for (int i = 0; i < 3; i++) SusunBantuan(i, kemajuan >= BukaDiHari[i], tinta, cokelat);

        SusunMenuBaru(nomor, tinta);

        Bagian mulai = BuatBagian("Grup_Mulai", 960f, 929f, 0.9f);
        mulai.denyut = true;
        mulai.besarSentuh = 1.07f;
        mulai.sentuh = Tombol(Gambar("Mulai", mulai.rt, Muat("Mulai"), 960f, 929f, 460f, 140f), Mulai);

        Bagian tutup = BuatBagian("Grup_Tutup", 1282f, 174f, 0.35f);
        tutup.besarSentuh = 1.15f;
        tutup.sentuh = Tombol(Gambar("Tutup", tutup.rt, Muat("Tutup"), 1282f, 174f, 110f, 118f), Kembali);
    }

    // Kartu "MENU BARU!" miring di kiri kertas, berisi gambar dan nama menu yang baru terbuka hari ini.
    // Tidak muncul di Hari 1 atau di hari tanpa menu baru.
    void SusunMenuBaru(int nomor, Color tinta)
    {
        System.Collections.Generic.List<string> baru = DataLevel.MenuBaru(nomor);
        System.Collections.Generic.List<Sprite> gambarMenu = new System.Collections.Generic.List<Sprite>();
        System.Collections.Generic.List<string> namaMenu = new System.Collections.Generic.List<string>();
        foreach (string nama in baru)
        {
            GameObject go = GameObject.Find(nama);
            SpriteRenderer sr = go != null ? go.GetComponent<SpriteRenderer>() : null;
            if (sr == null || sr.sprite == null) continue;
            gambarMenu.Add(sr.sprite);
            namaMenu.Add(DataLevel.NamaMenu(nama));
        }
        if (gambarMenu.Count == 0) return;

        Sprite kartu = LayarKalah.Muat("Jeda/Panel_Kartu");
        Sprite pita = LayarKalah.Muat("Jeda/Pita_Jeda");
        if (kartu == null || pita == null) return;

        const float X = 430f, Y = 585f;
        Bagian b = BuatBagian("Grup_MenuBaru", X, Y, 0.8f);
        b.rt.localRotation = Quaternion.Euler(0f, 0f, 4f);
        Gambar("Kartu", b.rt, kartu, X, Y, 340f, 238f);
        Gambar("Pita", b.rt, pita, X, Y - 118f, 380f, 87f);
        Teks("Judul", "MENU BARU!", X, Y - 112f, 46f, new Color32(0xFC, 0xF5, 0xE5, 255), b.rt);

        int n = gambarMenu.Count;
        float ukuran = n > 1 ? 104f : 130f;
        for (int i = 0; i < n; i++)
        {
            float x = X + (i - (n - 1) / 2f) * 130f;
            Image ikon = Gambar("Menu_" + i, b.rt, gambarMenu[i], x, Y + 2f, ukuran, ukuran);
            ikon.preserveAspect = true;
            Teks("Nama_" + i, namaMenu[i], x, Y + 78f, n > 1 ? 34f : 42f, tinta, b.rt);
        }
    }

    // Grup selebar rancangan dengan pivot di tengah bagiannya, jadi bisa membesar di tempat.
    Bagian BuatBagian(string nama, float x, float y, float tunda)
    {
        RectTransform rt = Kotak(nama, kertas, 960f, 540f, 1920f, 1080f);
        rt.pivot = new Vector2(x / 1920f, 1f - y / 1080f);
        rt.anchoredPosition = new Vector2(x - 960f, 540f - y);
        rt.localScale = Vector3.zero;

        CanvasGroup cg = rt.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;

        Bagian b = new Bagian { rt = rt, grup = cg, tunda = tunda };
        bagian.Add(b);
        return b;
    }

    void SusunBantuan(int i, bool terbuka, Color tinta, Color cokelat)
    {
        float x = 745f + 228f * i;
        terbukaKah[i] = terbuka;

        Bagian kartu = BuatBagian("Grup_Bantuan_" + i, x, 700f, 0.58f + 0.1f * i);
        kartu.besarSentuh = terbuka ? 1.09f : 1.03f;

        bantuan[i] = Kotak("Bantuan_" + i, kartu.rt, x, 661f, 200f, 190f);
        Transform induk = bantuan[i];

        // anak-anaknya memakai posisi relatif terhadap pusat kotak (y ke atas)
        kotak[i] = Anak("Kotak", induk, Muat(terbuka ? "Kotak_Terang" : "Kotak_Redup"), 0f, 5f, 240f, 240f);
        Image ikon = Anak("Ikon", induk, Muat("Ikon_" + i), 0f, 1f, 160f, 140f);
        if (!terbuka) ikon.color = new Color(0.9f, 0.85f, 0.8f, 0.5f);   // diredupkan, tetap kelihatan

        if (terbuka)
        {
            centang[i] = Anak("Centang", induk, Muat("Centang"), 88f, 85f, 72f, 72f).gameObject;
            centang[i].SetActive(false);
        }
        else Anak("Gembok", induk, Muat("Gembok"), 88f, 85f, 72f, 72f);

        Teks("Nama_" + i, Nama[i], x, 788f, 27f, terbuka ? tinta : new Color32(0x8A, 0x76, 0x60, 255), kartu.rt);
        if (terbuka)
        {
            Gambar("Koin_" + i, kartu.rt, Muat("Koin"), x - 28f, 828f, 48f, 48f);
            Teks("Harga_" + i, Harga[i].ToString(), x + 26f, 828f, 44f, tinta, kartu.rt);
        }
        else Teks("Syarat_" + i, "Buka di Hari " + BukaDiHari[i], x, 825f, 25f, cokelat, kartu.rt);

        int nomorBantuan = i;
        kotak[i].raycastTarget = true;
        Button b = bantuan[i].gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = kotak[i];
        b.onClick.AddListener(() => Pilih(nomorBantuan));
        kartu.sentuh = bantuan[i].gameObject.AddComponent<SentuhTombol>();
    }

    void Pilih(int i)
    {
        if (waktuKeluar >= 0f) return;

        // terkunci atau koin kurang: kotaknya bergetar
        if (!terbukaKah[i] || (!dipilih[i] && Sisa() < Harga[i]))
        {
            getar[i] = 1f;
            return;
        }
        dipilih[i] = !dipilih[i];
        kotak[i].sprite = Muat(dipilih[i] ? "Kotak_Pilih" : "Kotak_Terang");
        centang[i].SetActive(dipilih[i]);
        letupCentang[i] = 0f;   // centang meletup lagi, angka koin berhitung di Update
    }

    // Koin yang tersisa kalau semua bantuan terpilih dibeli.
    int Sisa()
    {
        int sisa = DataLevel.Koin;
        for (int i = 0; i < 3; i++)
            if (dipilih[i]) sisa -= Harga[i];
        return sisa;
    }

    // Koin baru dipotong dan bantuan baru berlaku saat MULAI ditekan.
    void Mulai()
    {
        if (!Terbuka || waktuKeluar >= 0f) return;
        DataLevel.Koin = Sisa();
        PlayerPrefs.Save();

        HudAtas hud = FindAnyObjectByType<HudAtas>();   // koin yang dibelanjakan langsung berkurang di papan atas
        if (hud != null && hud.Koin != null) hud.Koin.AturSaldo(DataLevel.Koin);

        if (dipilih[0])
        {
            BarWaktu waktuLevel = FindAnyObjectByType<BarWaktu>();
            if (waktuLevel != null) waktuLevel.AturDurasi(waktuLevel.durasiDetik + DetikTambahan);
        }
        if (dipilih[1])
        {
            TabungKesabaran tabung = FindAnyObjectByType<TabungKesabaran>();
            if (tabung != null) tabung.detikPerPesanan *= PengaliSabar;
        }
        if (dipilih[2])
        {
            BurgerManager manager = FindAnyObjectByType<BurgerManager>();
            if (manager != null) manager.pengaliKoin = 2;
        }

        waktuKeluar = 0f;   // permainan baru jalan setelah kertas terbang keluar
    }

    void Kembali()
    {
        if (waktuKeluar >= 0f) return;
        if (!Application.CanStreamedLevelBeLoaded(SceneMenu))
        {
            Debug.LogWarning("PanelHari: scene \"" + SceneMenu + "\" belum ada di Build Settings.");
            return;
        }
        Terbuka = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneMenu);
    }

    bool bunyiMasuk;

    // Semua animasi memakai waktu asli karena permainan sedang dihentikan.
    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
        if (kertas == null) return;
        if (TransisiBurger.Menutupi) return;   // kertas baru jatuh setelah animasi burger selesai
        waktu += dt;
        if (!bunyiMasuk) { bunyiMasuk = true; Suara.Kertas(); }

        AnimasiKertas(dt);
        AnimasiBagian(dt);
        AnimasiBantuan(dt);
    }

    // Kertas jatuh dari atas lalu bergoyang pelan; saat keluar terbang lagi ke atas.
    void AnimasiKertas(float dt)
    {
        float naik = 1200f * (1f - Pantul(Mathf.Clamp01(waktu / LamaJatuh)));
        float terang = Redup * Mathf.Clamp01(waktu / 0.35f);
        float goyang = 4.5f * Mathf.Exp(-2.6f * waktu) * Mathf.Sin(8f * waktu)
                     + 0.5f * Mathf.Sin(1.4f * waktu) * Mathf.Clamp01(waktu - 1f);

        if (waktuKeluar >= 0f)
        {
            waktuKeluar += dt;
            float k = Mathf.Clamp01(waktuKeluar / LamaKeluar);
            naik = 1200f * k * k * (2.7f * k - 1.7f);   // turun sedikit dulu, lalu melesat
            terang = Redup * (1f - k);
            if (k >= 1f)
            {
                Suara.Mulai();   // level dimulai
                Terbuka = false;
                Time.timeScale = 1f;
                Destroy(gameObject);
                return;
            }
        }

        gantung.anchoredPosition = new Vector2(0f, 540f - GantungY + naik);
        gantung.localRotation = Quaternion.Euler(0f, 0f, goyang);
        Color c = gelap.color;
        c.a = terang;
        gelap.color = c;
    }

    // Isi muncul bergantian, membesar saat disentuh, mengecil saat ditekan; MULAI berdenyut.
    void AnimasiBagian(float dt)
    {
        foreach (Bagian b in bagian)
        {
            float t = Mathf.Clamp01((waktu - b.tunda) / 0.3f);
            b.grup.alpha = Mathf.Clamp01(t / 0.6f);
            b.grup.blocksRaycasts = t > 0.5f;

            float tujuan = 1f;
            if (b.sentuh != null && b.sentuh.Ditekan) tujuan = 0.93f;
            else if (b.sentuh != null && b.sentuh.Disentuh) tujuan = b.besarSentuh;
            else if (b.denyut && t >= 1f) tujuan = 1f + 0.04f * Mathf.Sin(waktu * 4f);
            b.skala = Mathf.Lerp(b.skala, tujuan, 1f - Mathf.Exp(-20f * dt));

            float besar = t <= 0f ? 0f : (0.5f + 0.5f * Pantul(t)) * b.skala;
            b.rt.localScale = new Vector3(besar, besar, 1f);
        }
    }

    // Kotak terkunci bergetar, centang meletup, angka koin berhitung.
    void AnimasiBantuan(float dt)
    {
        for (int i = 0; i < 3; i++)
        {
            if (bantuan[i] == null) continue;
            getar[i] = Mathf.MoveTowards(getar[i], 0f, dt / 0.35f);
            bantuan[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(getar[i] * 25f) * 7f * getar[i]);

            if (centang[i] == null || !dipilih[i]) continue;
            letupCentang[i] = Mathf.Min(1f, letupCentang[i] + dt / 0.3f);
            float besar = Pantul(letupCentang[i]) * (1f + 0.6f * Mathf.Sin(letupCentang[i] * Mathf.PI));
            centang[i].transform.localScale = new Vector3(besar, besar, 1f);
        }

        int sisa = Sisa();
        float jauh = Mathf.Abs(sisa - angkaKoin);
        angkaKoin = Mathf.MoveTowards(angkaKoin, sisa, (60f + jauh * 7f) * dt);
        teksKoin.text = Mathf.RoundToInt(angkaKoin).ToString();
        float denyutKoin = 1f + (jauh > 0.5f ? 0.15f : 0f);
        teksKoin.rectTransform.localScale = Vector3.Lerp(teksKoin.rectTransform.localScale,
            new Vector3(denyutKoin, denyutKoin, 1f), 1f - Mathf.Exp(-18f * dt));
    }

    // 0 ke 1 dengan sedikit lewat lalu kembali.
    static float Pantul(float t)
    {
        float u = t - 1f;
        return 1f + u * u * (2.7f * u + 1.7f);
    }

    // ---------- pembantu ----------
    static Sprite Muat(string nama)
    {
        Sprite s;
        if (gambar.TryGetValue(nama, out s) && s != null) return s;
        Texture2D tex = Resources.Load<Texture2D>("PanelHari/" + nama);
        if (tex == null)
        {
            Debug.LogWarning("PanelHari: gambar tidak ditemukan: " + nama);
            return null;
        }
        s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        gambar[nama] = s;
        return s;
    }

    // Posisi = titik tengah pada rancangan 1920x1080 (sumbu y ke bawah).
    static RectTransform Kotak(string nama, Transform induk, float x, float y, float lebar, float tinggi)
    {
        RectTransform rt = (RectTransform)new GameObject(nama, typeof(RectTransform)).transform;
        rt.SetParent(induk, false);
        rt.sizeDelta = new Vector2(lebar, tinggi);
        rt.anchoredPosition = new Vector2(x - 960f, 540f - y);
        return rt;
    }

    static Image Gambar(string nama, Transform induk, Sprite sprite, float x, float y, float lebar, float tinggi)
    {
        Image img = Kotak(nama, induk, x, y, lebar, tinggi).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    static Image Anak(string nama, Transform induk, Sprite sprite, float geserX, float geserY, float lebar, float tinggi)
    {
        Image img = Gambar(nama, induk, sprite, 960f, 540f, lebar, tinggi);
        img.rectTransform.anchoredPosition = new Vector2(geserX, geserY);
        return img;
    }

    TMP_Text Teks(string nama, string isi, float x, float y, float ukuran, Color warna, Transform induk)
    {
        TextMeshProUGUI t = Kotak(nama, induk, x, y, 400f, ukuran * 1.3f).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = isi;
        t.fontSize = ukuran;
        t.color = warna;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static SentuhTombol Tombol(Image img, UnityEngine.Events.UnityAction aksi)
    {
        img.raycastTarget = true;
        Button b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(aksi);
        return img.gameObject.AddComponent<SentuhTombol>();
    }
}
