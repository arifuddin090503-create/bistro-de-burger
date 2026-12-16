using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Layar "Hari Selesai" beranimasi: bintang menghantam satu per satu, konfeti meledak dari tengah,
// total koin di pojok kanan atas bertambah. Ukuran pita, bar, tombol, dan papan koin sama dengan LayarKalah.
// Klik di mana saja untuk langsung melompati animasi.
public class LayarMenang : MonoBehaviour
{
    static readonly Color Krem = new Color32(0xFC, 0xF5, 0xE5, 255);
    static readonly Color Emas = new Color32(0xFF, 0xD2, 0x3F, 255);
    static readonly Color[] WarnaKonfeti =
    {
        new Color32(0xFF, 0xD2, 0x3F, 255), new Color32(0x54, 0xB1, 0x42, 255), new Color32(0xD9, 0x45, 0x2B, 255),
        new Color32(0xFC, 0xF5, 0xE5, 255), new Color32(0x4F, 0xA8, 0xD8, 255)
    };
    static readonly Vector2 Pusat = new Vector2(0f, 110f);     // pusat ledakan (di sekitar bintang)

    class Pecahan
    {
        public RectTransform rt;
        public Vector2 sebar, jatuh;
        public float tunda, lama, sudut, putar;
    }

    class Bintang
    {
        public RectTransform rt;
        public Image cincin;
        public float saat;                   // -1 = bintang ini tidak didapat
        public bool berbunyi;
    }
    int bintangBerbunyi;
    bool menangBerbunyi;

    readonly List<Pecahan> konfeti = new List<Pecahan>();
    readonly Bintang[] bintang = new Bintang[3];
    readonly RectTransform[] koinTerbang = new RectTransform[6];
    readonly List<RectTransform> tombol = new List<RectTransform>();
    readonly List<SentuhTombol> sentuh = new List<SentuhTombol>();
    readonly List<float> skalaTombol = new List<float>();

    RectTransform panggung, sinar, pita, bar, isiPotong, papanKoin;
    Image kilat, gelombang;
    TMP_Text teksKoin, teksTambah;
    TMP_FontAsset font;
    Material garisKrem;
    int koin;
    float waktu, ledakan, selesai;
    bool adaLanjut;

    // false kalau gambarnya belum ada (HasilLevel lalu memakai panel lama).
    public static bool Tampil(int progres, int target, int koinDidapat, int jumlahBintang, TMP_FontAsset font,
                              Sprite bintangIsi, Sprite bintangKosong, Sprite gambarPita,
                              Sprite gambarRumah, Sprite gambarUlangi, Sprite gambarLanjut,
                              UnityAction rumah, UnityAction ulangi, UnityAction lanjut)
    {
        if (Resources.Load<Texture2D>("Menang/Sinar") == null || bintangIsi == null || gambarPita == null) return false;

        GameObject go = new GameObject("Layar_Menang_Animasi", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas kanvas = go.GetComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 600;
        CanvasScaler skala = go.GetComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        LayarMenang layar = go.AddComponent<LayarMenang>();
        layar.font = font != null ? font : TMP_Settings.defaultFontAsset;
        layar.koin = koinDidapat;
        foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
            if (m.name == "LilitaOne - Krem Garis") { layar.garisKrem = m; break; }

        layar.SusunLatar();
        layar.SusunBintang(jumlahBintang, bintangIsi, bintangKosong);
        layar.SusunIsi(progres, target, gambarPita, gambarRumah, gambarUlangi, gambarLanjut, rumah, ulangi, lanjut);
        layar.SusunKonfeti();
        layar.Animasikan(0f);
        return true;
    }

    void SusunLatar()
    {
        Image latar = LayarKalah.Gambar("Latar", transform, null, 960f, 540f, 4000f, 3000f);
        latar.color = new Color32(0xD9, 0x75, 0x3A, 255);
        latar.raycastTarget = true;
        Button lompat = latar.gameObject.AddComponent<Button>();
        lompat.transition = Selectable.Transition.None;
        lompat.onClick.AddListener(() => waktu = Mathf.Max(waktu, selesai));

        panggung = LayarKalah.Kotak("Panggung", transform, 960f, 540f, 1920f, 1080f);
        Image s = LayarKalah.Gambar("Sinar", panggung, LayarKalah.Muat("Menang/Sinar"), 960f, 360f, 2800f, 2800f);
        s.color = new Color32(0xE6, 0x91, 0x52, 255);
        sinar = s.rectTransform;
    }

    // Yang didapat menghantam bergantian (kiri, kanan, lalu tengah); yang tidak didapat tetap gelap.
    void SusunBintang(int jumlah, Sprite isi, Sprite kosong)
    {
        float[] x = { 748f, 960f, 1172f };
        float[] y = { 302f, 250f, 302f };
        float[] besar = { 230f, 270f, 230f };
        float[] miring = { 14f, 0f, -14f };

        float saat = 0.4f, terakhir = 0.4f;
        foreach (int i in new[] { 0, 2, 1 })
        {
            Bintang b = bintang[i] = new Bintang { saat = -1f };
            if (kosong != null)
                LayarKalah.Gambar("Alas_" + i, panggung, kosong, x[i], y[i], besar[i], besar[i])
                    .rectTransform.localRotation = Quaternion.Euler(0f, 0f, miring[i]);

            Image img = LayarKalah.Gambar("Bintang_" + i, panggung, isi, x[i], y[i], besar[i], besar[i]);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, miring[i]);
            b.rt = img.rectTransform;

            b.cincin = LayarKalah.Gambar("Cincin_" + i, panggung, LayarKalah.Muat("Menang/Cincin"), x[i], y[i], 450f, 450f);

            if (i >= jumlah) continue;
            b.saat = terakhir = saat;
            saat += 0.6f;
        }
        ledakan = terakhir + 0.25f;
        selesai = ledakan + 2.6f;
    }

    void SusunIsi(int progres, int target, Sprite gambarPita, Sprite gambarRumah, Sprite gambarUlangi, Sprite gambarLanjut,
                  UnityAction rumah, UnityAction ulangi, UnityAction lanjut)
    {
        pita = LayarKalah.Kotak("Pita", panggung, 960f, 500f, 752f, 172f);
        LayarKalah.Anak("Gambar", pita, gambarPita, 0f, 0f, 752f, 172f);
        Tulis("Judul", pita, "HARI SELESAI!", 0f, 15f, 82f, Krem);

        // bar yang sama dengan layar kalah, kali ini penuh sampai bendera
        bar = LayarKalah.Kotak("Bar", panggung, 960f, 696f, 756f, 96f);
        LayarKalah.Anak("Bingkai", bar, LayarKalah.Muat("Kalah/Bar_Bingkai"), 0f, 0f, 756f, 96f);
        Image potong = LayarKalah.Anak("Potong", bar, null, 0f, 0f, 0f, 58f);
        potong.color = Color.clear;
        potong.gameObject.AddComponent<RectMask2D>();
        isiPotong = potong.rectTransform;
        isiPotong.pivot = new Vector2(0f, 0.5f);
        isiPotong.anchoredPosition = new Vector2(-359f, 0f);
        Image isi = LayarKalah.Anak("Isi", isiPotong, LayarKalah.Muat("Kalah/Bar_Isi"), 0f, 0f, 718f, 58f);
        isi.rectTransform.anchorMin = isi.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        isi.rectTransform.pivot = new Vector2(0f, 0.5f);
        isi.rectTransform.anchoredPosition = Vector2.zero;
        Tulis("Angka", bar, progres + " / " + target, 0f, 0f, 48f, Krem);
        LayarKalah.Anak("Bendera", bar, LayarKalah.Muat("Hud/Ikon_Bendera"), 388f, 34f, 140f, 140f);

        adaLanjut = lanjut != null;
        BuatTombol("Rumah", adaLanjut ? 735f : 847f, gambarRumah, rumah);
        BuatTombol("Ulangi", adaLanjut ? 960f : 1073f, gambarUlangi, ulangi);
        if (adaLanjut) BuatTombol("Lanjut", 1185f, gambarLanjut, lanjut);

        // papan koin: ukuran dan letak sama dengan layar kalah
        papanKoin = LayarKalah.Kotak("Papan_Koin", panggung, 1710f, 96f, 290f, 90f);
        LayarKalah.Anak("Papan", papanKoin, LayarKalah.Muat("Kalah/Pil_Koin_Hasil"), 0f, 0f, 290f, 90f);
        LayarKalah.Anak("Koin", papanKoin, LayarKalah.Muat("Koin/Koin_Depan"), -116f, 1f, 106f, 106f);
        teksKoin = Tulis("Angka", papanKoin, (DataLevel.Koin - koin).ToString(), 30f, 1f, 48f, Krem);
        teksTambah = Tulis("Tambah", papanKoin, "+" + koin, 30f, -84f, 52f, Emas);

        for (int i = 0; i < koinTerbang.Length; i++)
            koinTerbang[i] = LayarKalah.Gambar("Koin_Terbang_" + i, panggung, LayarKalah.Muat("Koin/Koin_Depan"),
                                               960f, 696f, 84f, 84f).rectTransform;
    }

    void BuatTombol(string nama, float x, Sprite gambar, UnityAction aksi)
    {
        RectTransform rt = LayarKalah.Kotak(nama, panggung, x, 958f, 178f, 172f);
        sentuh.Add(LayarKalah.Tombol(LayarKalah.Anak("Gambar", rt, gambar, 0f, 0f, 178f, 172f), aksi));
        tombol.Add(rt);
        skalaTombol.Add(1f);
    }

    void SusunKonfeti()
    {
        kilat = LayarKalah.Gambar("Kilat", transform, LayarKalah.Muat("Menang/Cakram"), 960f, 430f, 600f, 600f);
        gelombang = LayarKalah.Gambar("Gelombang", transform, LayarKalah.Muat("Menang/Cincin"), 960f, 430f, 1100f, 1100f);

        Sprite potong = LayarKalah.Muat("Menang/Potong");
        Sprite bulat = LayarKalah.Muat("Menang/Bulat");
        System.Random acak = new System.Random();

        for (int i = 0; i < 140; i++)
        {
            bool bundar = i % 4 == 0;
            Image img = LayarKalah.Gambar("Konfeti", transform, bundar ? bulat : potong, 960f, 430f,
                                          bundar ? 22f : 19f, bundar ? 22f : 32f);
            img.color = WarnaKonfeti[i % WarnaKonfeti.Length];
            img.enabled = false;

            float sudut = i * 2.39996f;                        // tersebar rata ke segala arah
            float jauh = (i < 95 ? 650f : 400f) * (0.35f + 0.65f * (float)acak.NextDouble());
            Vector2 arah = new Vector2(Mathf.Cos(sudut) * 1.45f, Mathf.Sin(sudut) * 0.9f);
            konfeti.Add(new Pecahan
            {
                rt = img.rectTransform,
                sebar = arah * jauh,
                jatuh = new Vector2(Mathf.Cos(sudut) * 90f, -480f - 340f * (float)acak.NextDouble()),
                tunda = i < 95 ? 0f : 0.2f,
                lama = 2.2f + 0.8f * (float)acak.NextDouble(),
                sudut = i * 40f,
                putar = (i % 2 == 0 ? 1f : -1f) * (300f + 400f * (float)acak.NextDouble())
            });
        }
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);   // permainan sedang dihentikan
        waktu += dt;
        Animasikan(dt);
    }

    void Animasikan(float dt)
    {
        float t = waktu;
        sinar.localRotation = Quaternion.Euler(0f, 0f, 8f * t);

        // bintang menghantam: layar ikut tersentak tiap kali
        float sentak = 0f;
        for (int i = 0; i < 3; i++)
        {
            Bintang b = bintang[i];
            float s = b.saat < 0f ? -1f : t - b.saat;
            if (s >= 0.16f && !b.berbunyi) { b.berbunyi = true; Suara.Bintang(bintangBerbunyi++); }
            LayarKalah.Skala(b.rt, s < 0f ? 0f : LayarKalah.Kunci(s, 0f, 2.4f, 0.16f, 0.88f, 0.26f, 1.08f, 0.36f, 1f));

            bool bergelombang = s >= 0.1f && s < 0.55f;
            b.cincin.enabled = bergelombang;
            if (bergelombang)
            {
                float k = (s - 0.1f) / 0.45f;
                LayarKalah.Skala(b.cincin.rectTransform, Mathf.Sqrt(k));
                b.cincin.color = new Color(1f, 0.95f, 0.77f, 1f - k);
            }
            if (s >= 0.1f && s < 0.35f) sentak = Mathf.Sin((s - 0.1f) / 0.25f * Mathf.PI * 2f) * (i == 1 ? 34f : 22f) * (1f - (s - 0.1f) / 0.25f);
        }
        panggung.anchoredPosition = new Vector2(0f, -sentak);

        if (t >= ledakan && !menangBerbunyi) { menangBerbunyi = true; Suara.Menang(); }
        AnimasiLedakan(t - ledakan);

        float u = t - ledakan;
        LayarKalah.Skala(pita, u < 0.2f ? 0f : LayarKalah.Kunci(u, 0.2f, 1.9f, 0.52f, 0.88f, 0.68f, 1.08f, 0.82f, 1f));

        bar.gameObject.SetActive(u >= 0.6f);
        isiPotong.sizeDelta = new Vector2(718f * Mathf.Clamp01((u - 0.65f) / 0.55f), 58f);

        AnimasiKoin(u);
        AnimasiTombol(u, dt);
    }

    void AnimasiLedakan(float u)
    {
        bool menyala = u >= 0f && u < 0.4f;
        kilat.enabled = menyala;
        if (menyala)
        {
            LayarKalah.Skala(kilat.rectTransform, LayarKalah.Kunci(u, 0f, 0f, 0.18f, 1f, 0.4f, 1.2f));
            kilat.color = new Color(1f, 0.95f, 0.77f, 0.9f * (1f - u / 0.4f));
        }
        bool menyebar = u >= 0f && u < 0.65f;
        gelombang.enabled = menyebar;
        if (menyebar)
        {
            LayarKalah.Skala(gelombang.rectTransform, Mathf.Sqrt(u / 0.65f));
            gelombang.color = new Color(0.99f, 0.96f, 0.9f, 1f - u / 0.65f);
        }

        foreach (Pecahan p in konfeti)
        {
            float s = u - p.tunda;
            bool tampak = s >= 0f && s < p.lama;
            Image img = p.rt.GetComponent<Image>();
            img.enabled = tampak;
            if (!tampak) continue;

            // meletus cepat lalu melambat, setelah itu jatuh makin kencang
            float letus = 1f - Mathf.Pow(1f - Mathf.Clamp01(s / 0.45f), 3f);
            float turun = Mathf.Clamp01((s - 0.4f) / (p.lama - 0.4f));
            p.rt.anchoredPosition = Pusat + p.sebar * letus + p.jatuh * Mathf.Pow(turun, 1.7f);
            p.rt.localRotation = Quaternion.Euler(0f, 0f, p.sudut + p.putar * s);

            Color c = img.color;
            c.a = Mathf.Clamp01((p.lama - s) / 0.4f);
            img.color = c;
        }
    }

    // Sama dengan layar kalah: papan turun, koin dan "+N" terbang masuk, total bertambah.
    void AnimasiKoin(float u)
    {
        papanKoin.anchoredPosition = new Vector2(750f, 444f + LayarKalah.Kunci(u, 0.7f, 240f, 1f, -17f, 1.15f, 0f));

        bool terbang = koin > 0 && u >= 1.2f && u < 1.95f;
        teksTambah.enabled = terbang;
        if (terbang)
        {
            teksTambah.rectTransform.anchoredPosition = new Vector2(30f, LayarKalah.Kunci(u, 1.2f, -100f, 1.4f, -84f, 1.65f, -84f, 1.95f, 0f));
            LayarKalah.Skala(teksTambah.rectTransform, LayarKalah.Kunci(u, 1.2f, 0f, 1.4f, 1.25f, 1.5f, 1f, 1.7f, 1f, 1.95f, 0.5f));
        }

        Vector2 dari = new Vector2(0f, -156f), ke = new Vector2(634f, 445f);
        for (int i = 0; i < koinTerbang.Length; i++)
        {
            float k = (u - 1.3f - 0.09f * i) / 0.55f;
            bool tampak = koin > 0 && k >= 0f && k < 1f;
            koinTerbang[i].gameObject.SetActive(tampak);
            if (!tampak) continue;
            Vector2 lengkung = new Vector2((i % 5 - 2) * 170f, 230f) * Mathf.Sin(k * Mathf.PI);
            koinTerbang[i].anchoredPosition = Vector2.Lerp(dari, ke, k * k) + lengkung;
        }

        float masuk = Mathf.Clamp01((u - 1.85f) / 0.55f);
        teksKoin.text = (DataLevel.Koin - koin + Mathf.RoundToInt(koin * masuk)).ToString();
        LayarKalah.Skala(papanKoin, koin > 0 ? LayarKalah.Kunci(u, 1.85f, 1f, 1.98f, 1.16f, 2.2f, 1f) : 1f);
    }

    void AnimasiTombol(float u, float dt)
    {
        float halus = 1f - Mathf.Exp(-20f * dt);
        float denyut = 1f + 0.07f * Mathf.Max(0f, Mathf.Sin(waktu * 9f)) * (Mathf.Repeat(waktu, 1.4f) < 0.7f ? 1f : 0f);

        for (int i = 0; i < tombol.Count; i++)
        {
            float mulai = 1.05f + 0.1f * i;
            float muncul = u < mulai ? 0f : LayarKalah.Kunci(u, mulai, 0.4f, mulai + 0.2f, 1.12f, mulai + 0.35f, 1f);
            bool utama = adaLanjut ? i == 2 : i == 1;     // tombol yang disarankan berdenyut
            skalaTombol[i] = Mathf.Lerp(skalaTombol[i], LayarKalah.Reaksi(sentuh[i], 1.12f, utama ? denyut : 1f), halus);
            LayarKalah.Skala(tombol[i], muncul * skalaTombol[i]);
        }
    }

    TMP_Text Tulis(string nama, Transform induk, string isi, float geserX, float geserY, float ukuran, Color warna)
    {
        RectTransform rt = LayarKalah.Kotak(nama, induk, 960f, 540f, 900f, ukuran * 1.3f);
        rt.anchoredPosition = new Vector2(geserX, geserY);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = isi;
        t.fontSize = ukuran;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        if (garisKrem != null)
        {
            t.fontSharedMaterial = garisKrem;
            t.color = warna == Krem ? Color.white : warna;   // warna kremnya sudah ada di bahan hurufnya
        }
        else t.color = warna;
        return t;
    }
}
