using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tombol jeda di kiri bawah, di sebelah kiri roti. Menekannya (atau tombol Esc) menghentikan waktu
// dan membuka menu: panel kayu dengan pita "JEDA" dan tiga tombol (rumah, lanjut, ulangi) yang gambarnya sama
// dengan layar hasil. Dibuat lewat kode oleh HasilLevel, jadi tidak perlu diatur di scene.
// Gambar ada di Assets/Resources/Jeda.
public class MenuJeda : MonoBehaviour
{
    public static bool Terbuka { get; private set; }   // dibaca game supaya klik di belakang menu diabaikan

    static readonly Color Krem = new Color32(0xFC, 0xF5, 0xE5, 255);

    // Letak tombol jeda pada rancangan 1920x1080 (titik tengah, y ke bawah): di ruang kosong sebelah kiri roti bawah (roti di x 126-260, y 962).
    const float TombolX = 62f;
    const float TombolY = 962f;

    TMP_FontAsset font;
    Material garisKrem;
    string namaSceneMenu;
    BurgerManager manager;

    RectTransform tombolJeda, isi, judul;
    Image gelap;
    SentuhTombol sentuhJeda;
    readonly RectTransform[] baris = new RectTransform[3];
    readonly SentuhTombol[] sentuh = new SentuhTombol[3];
    readonly float[] skala = { 1f, 1f, 1f };
    float jedaJeda = 1f;     // kecil saat disentuh
    float waktuBuka = 99f;

    HasilLevel pemilik;
    Transform letak;
    bool sudahCariLetak;

    // Gambar contoh di scene hanya penanda letak; yang tampil dan bisa ditekan adalah tombol di canvas.
    void CariLetak()
    {
        sudahCariLetak = true;
        GameObject g = GameObject.Find("Tombol_Jeda_Letak");
        if (g == null) return;
        letak = g.transform;
        SpriteRenderer sr = g.GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = false;
    }

    public static void Pasang(TMP_FontAsset font, string namaSceneMenu, HasilLevel pemilik)
    {
        if (FindAnyObjectByType<MenuJeda>() != null) return;
        if (Resources.Load<Texture2D>("Jeda/Tombol_Jeda") == null) return;   // gambar belum ada

        GameObject go = new GameObject("Menu_Jeda", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas kanvas = go.GetComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 400;   // di bawah layar menang/kalah (600)
        CanvasScaler cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        MenuJeda m = go.AddComponent<MenuJeda>();
        m.font = font != null ? font : TMP_Settings.defaultFontAsset;
        m.namaSceneMenu = namaSceneMenu;
        m.pemilik = pemilik;
        m.manager = FindAnyObjectByType<BurgerManager>();
        foreach (Material bahan in Resources.FindObjectsOfTypeAll<Material>())
            if (bahan.name == "LilitaOne - Krem Garis") { m.garisKrem = bahan; break; }
        m.Susun();
    }

    void Susun()
    {
        // Tombol jeda hijau kecil, di kiri bawah, di sebelah kiri roti.
        tombolJeda = LayarKalah.Kotak("Tombol_Jeda", transform, TombolX, TombolY, 82f, 79f);
        Image gambarJeda = LayarKalah.Anak("Gambar", tombolJeda, LayarKalah.Muat("Jeda/Tombol_Jeda"), 0f, 0f, 82f, 79f);
        sentuhJeda = LayarKalah.Tombol(gambarJeda, Buka);

        // Latar gelap yang menahan klik ke permainan.
        gelap = LayarKalah.Gambar("Gelap", transform, null, 960f, 540f, 4000f, 3000f);
        gelap.color = new Color(0f, 0f, 0f, 0f);
        gelap.raycastTarget = true;
        gelap.gameObject.SetActive(false);

        // Panel kayu + pita judul + tiga tombol, semuanya gambar yang sudah dipakai layar hasil.
        isi = LayarKalah.Kotak("Isi", gelap.transform, 960f, 540f, 1920f, 1080f);
        LayarKalah.Anak("Panel", isi, LayarKalah.Muat("Jeda/Panel_Hasil"), 0f, -50f, 820f, 371f);
        // Gambar panel punya garis pembatas dua baris (untuk skor dan koin); di sini tidak dipakai, jadi ditutup warna krem panel.
        LayarKalah.Anak("Tutup_Garis", isi, null, 0f, -54f, 704f, 12f).color = new Color32(252, 245, 229, 255);

        judul = LayarKalah.Kotak("Judul", isi, 960f, 404f, 620f, 142f);
        LayarKalah.Anak("Pita", judul, LayarKalah.Muat("Jeda/Pita_Jeda"), 0f, 0f, 620f, 142f);
        Tulis("Teks", judul, "JEDA", 0f, 12f, 68f);

        string[] gambar = { "Tombol_Rumah", "Tombol_Main", "Tombol_Ulangi" };
        float[] x = { -245f, 0f, 245f };
        float[] lebar = { 178f, 214f, 178f };
        float[] tinggi = { 172f, 207f, 172f };
        UnityEngine.Events.UnityAction[] aksi = { KeMenu, Tutup, Ulangi };
        for (int i = 0; i < 3; i++)
        {
            baris[i] = LayarKalah.Kotak("Tombol_" + i, isi, 960f + x[i], 598f, lebar[i], tinggi[i]);
            Image img = LayarKalah.Anak("Gambar", baris[i], LayarKalah.Muat("Jeda/" + gambar[i]), 0f, 0f, lebar[i], tinggi[i]);
            sentuh[i] = LayarKalah.Tombol(img, aksi[i]);
        }
    }

    void Buka()
    {
        if (Terbuka) return;
        Terbuka = true;
        Time.timeScale = 0f;
        waktuBuka = 0f;
        gelap.gameObject.SetActive(true);
    }

    void Tutup()
    {
        if (!Terbuka) return;
        Terbuka = false;
        Time.timeScale = 1f;
        gelap.gameObject.SetActive(false);
    }

    void Ulangi()
    {
        Terbuka = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void KeMenu()
    {
        Terbuka = false;
        Time.timeScale = 1f;
        if (!string.IsNullOrEmpty(namaSceneMenu) && Application.CanStreamedLevelBeLoaded(namaSceneMenu))
            SceneManager.LoadScene(namaSceneMenu);
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        if (Terbuka) Time.timeScale = 1f;
        Terbuka = false;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);

        // Tombol jeda hanya ada saat level sedang dimainkan.
        bool bisaJeda = !PanelHari.Terbuka && !TransisiBurger.Menutupi && (manager == null || !manager.Selesai);
        if (!bisaJeda && Terbuka) Tutup();
        tombolJeda.gameObject.SetActive(bisaJeda);

#if ENABLE_INPUT_SYSTEM
        bool esc = UnityEngine.InputSystem.Keyboard.current != null &&
                   UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        bool esc = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (bisaJeda && esc)
        {
            if (Terbuka) Tutup(); else Buka();
        }

        // Letak: kalau di scene ada objek "Tombol_Jeda_Letak" (dibuat lewat Tools > Pasang Tombol Jeda di Scene),
        // tombol mengikuti posisi dan ukurannya. Kalau tidak ada, dipakai angka dari Inspector HasilLevel.
        Vector2 p = pemilik != null ? pemilik.posisiTombolJeda : new Vector2(TombolX, TombolY);
        float besar = 1f;
        if (letak == null && !sudahCariLetak) CariLetak();
        if (letak != null)
        {
            Camera kamera = Camera.main;
            SpriteRenderer sr = letak.GetComponent<SpriteRenderer>();
            if (kamera != null && kamera.orthographic)
            {
                float pikselPerSatuan = 1080f / (2f * kamera.orthographicSize);
                Vector3 titik = letak.position - kamera.transform.position;
                p = new Vector2(960f + titik.x * pikselPerSatuan, 540f - titik.y * pikselPerSatuan);
                if (sr != null && sr.sprite != null)
                    besar = sr.sprite.bounds.size.x * letak.lossyScale.x * pikselPerSatuan / 82f;
            }
        }
        tombolJeda.anchoredPosition = new Vector2(p.x - 960f, 540f - p.y);

        float halus = 1f - Mathf.Exp(-20f * dt);
        jedaJeda = Mathf.Lerp(jedaJeda, LayarKalah.Reaksi(sentuhJeda, 1.12f, 1f), halus);
        LayarKalah.Skala(tombolJeda, jedaJeda * besar);

        if (!Terbuka) return;

        waktuBuka += dt;
        gelap.color = new Color(0.1f, 0.05f, 0.02f, 0.72f * Mathf.Clamp01(waktuBuka / 0.2f));
        LayarKalah.Skala(isi, LayarKalah.Kunci(waktuBuka, 0f, 0.6f, 0.18f, 1.05f, 0.3f, 1f));
        LayarKalah.Skala(judul, LayarKalah.Kunci(waktuBuka, 0.1f, 0f, 0.28f, 1.15f, 0.4f, 1f));
        for (int i = 0; i < 3; i++)
        {
            float mulai = 0.12f + 0.07f * i;
            float muncul = LayarKalah.Kunci(waktuBuka, mulai, 0f, mulai + 0.18f, 1.1f, mulai + 0.3f, 1f);
            skala[i] = Mathf.Lerp(skala[i], LayarKalah.Reaksi(sentuh[i], 1.1f, 1f), halus);
            LayarKalah.Skala(baris[i], muncul * skala[i]);
        }
    }

    TMP_Text Tulis(string nama, Transform induk, string isiTeks, float geserX, float geserY, float ukuran)
    {
        RectTransform rt = LayarKalah.Kotak(nama, induk, 960f, 540f, 900f, ukuran * 1.3f);
        rt.anchoredPosition = new Vector2(geserX, geserY);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = isiTeks;
        t.fontSize = ukuran;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        if (garisKrem != null) t.fontSharedMaterial = garisKrem;
        t.color = garisKrem != null ? Color.white : Krem;   // warna kremnya sudah ada di bahan hurufnya
        return t;
    }
}
