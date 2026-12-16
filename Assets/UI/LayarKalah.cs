using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Layar "Waktu Habis" beranimasi: weker berdering lalu retak, bar target mentok, "Kurang N lagi!",
// total koin di pojok kanan atas (koin level ini terbang masuk), dan tombol COBA LAGI. Dibuat lewat kode oleh HasilLevel.
// Klik di mana saja untuk langsung melompati animasi.
public class LayarKalah : MonoBehaviour
{
    const float Selesai = 4.8f;         // detik sampai semua sudah tampil

    static readonly Color Krem = new Color32(0xFC, 0xF5, 0xE5, 255);
    static readonly Color Tinta = new Color32(0x3A, 0x17, 0x09, 255);
    static readonly Color Emas = new Color32(0xFF, 0xD2, 0x3F, 255);

    RectTransform panggung, sinar, weker, pita, bar, isiPotong, kurang, papanKoin, tombolRumah, tombolCoba;
    Image kilatan, retak;
    TMP_Text teksKoin, teksTambah;
    SentuhTombol sentuhRumah, sentuhCoba;
    TMP_FontAsset font;
    Material garisKrem;                 // gaya huruf yang sama dengan layar pilih level dan strip atas
    float waktu;
    float porsi;
    int koin;
    float skalaRumah = 1f, skalaCoba = 1f;

    // false kalau gambarnya belum ada (HasilLevel lalu memakai panel lama).
    public static bool Tampil(int progres, int target, int koinDidapat, TMP_FontAsset font,
                              Sprite gambarWeker, Sprite gambarPita, Sprite gambarRumah,
                              UnityAction ulangi, UnityAction rumah, Sprite bintangKosong = null)
    {
        if (Resources.Load<Texture2D>("Kalah/Sinar") == null || gambarWeker == null || gambarPita == null) return false;

        GameObject go = new GameObject("Layar_Kalah_Animasi", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas kanvas = go.GetComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 600;
        CanvasScaler skala = go.GetComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        LayarKalah layar = go.AddComponent<LayarKalah>();
        layar.font = font != null ? font : TMP_Settings.defaultFontAsset;
        layar.koin = koinDidapat;
        foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
            if (m.name == "LilitaOne - Krem Garis") { layar.garisKrem = m; break; }
        layar.porsi = target > 0 ? Mathf.Clamp01(progres / (float)target) : 0f;
        layar.Susun(progres, target, gambarWeker, gambarPita, gambarRumah, ulangi, rumah, bintangKosong);
        Suara.Kalah();
        return true;
    }

    void Susun(int progres, int target, Sprite gambarWeker, Sprite gambarPita, Sprite gambarRumah,
               UnityAction ulangi, UnityAction rumah, Sprite bintangKosong)
    {
        Image latar = Gambar("Latar", transform, null, 960f, 540f, 4000f, 3000f);
        latar.color = new Color32(0x3B, 0x12, 0x0D, 255);
        latar.raycastTarget = true;
        Button lompat = latar.gameObject.AddComponent<Button>();
        lompat.transition = Selectable.Transition.None;
        lompat.onClick.AddListener(() => waktu = Mathf.Max(waktu, Selesai));

        panggung = Kotak("Panggung", transform, 960f, 540f, 1920f, 1080f);
        sinar = Gambar("Sinar", panggung, Muat("Sinar"), 960f, 282f, 2600f, 2600f).rectTransform;
        Gambar("Tepi", panggung, Muat("Tepi"), 960f, 540f, 2300f, 1300f);

        // tiga bintang kosong: pemain kalah = 0 bintang
        if (bintangKosong != null)
        {
            float[] bx = { 690f, 960f, 1230f };
            float[] by = { 190f, 66f, 190f };
            float[] bs = { 170f, 140f, 170f };
            float[] bm = { 14f, 0f, -14f };
            for (int i = 0; i < 3; i++)
                Gambar("Bintang_Kosong_" + i, panggung, bintangKosong, bx[i], by[i], bs[i], bs[i])
                    .rectTransform.localRotation = Quaternion.Euler(0f, 0f, bm[i]);
        }

        weker = Kotak("Weker", panggung, 960f, 232f, 340f, 260f);
        Anak("Gambar", weker, gambarWeker, 0f, 0f, 340f, 260f);
        retak = Anak("Retak", weker, Muat("Retak"), 0f, 5f, 200f, 200f);

        pita = Kotak("Pita", panggung, 960f, 500f, 752f, 172f);
        Anak("Gambar", pita, gambarPita, 0f, 0f, 752f, 172f);
        Tulis("Judul", pita, "WAKTU HABIS!", 0f, 15f, 82f, Krem, true);

        bar = Kotak("Bar", panggung, 960f, 678f, 756f, 96f);
        Anak("Bingkai", bar, Muat("Bar_Bingkai"), 0f, 0f, 756f, 96f);
        // isi bar dipotong dari kiri supaya ujungnya tetap bulat
        isiPotong = Anak("Potong", bar, null, 0f, 0f, 0f, 58f).rectTransform;
        isiPotong.GetComponent<Image>().color = Color.clear;
        isiPotong.gameObject.AddComponent<RectMask2D>();
        isiPotong.pivot = new Vector2(0f, 0.5f);
        isiPotong.anchoredPosition = new Vector2(-359f, 0f);
        Image isi = Anak("Isi", isiPotong, Muat("Bar_Isi"), 0f, 0f, 718f, 58f);
        isi.rectTransform.anchorMin = isi.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        isi.rectTransform.pivot = new Vector2(0f, 0.5f);
        isi.rectTransform.anchoredPosition = Vector2.zero;
        Tulis("Angka", bar, progres + " / " + target, 0f, 0f, 48f, Krem, true);
        Anak("Bendera", bar, Muat("Hud/Ikon_Bendera"), 388f, 34f, 140f, 140f);

        kurang = Kotak("Kurang", panggung, 960f, 808f, 900f, 110f);
        Tulis("Teks", kurang, "Kurang " + Mathf.Max(0, target - progres) + " lagi!", 0f, 0f, 82f, Emas, true);

        tombolRumah = Kotak("Rumah", panggung, 641f, 958f, 178f, 172f);
        sentuhRumah = Tombol(Anak("Gambar", tombolRumah, gambarRumah, 0f, 0f, 178f, 172f), rumah);

        tombolCoba = Kotak("Coba_Lagi", panggung, 1067f, 958f, 600f, 176f);
        Image coba = Anak("Gambar", tombolCoba, Muat("Tombol_Coba"), 0f, 0f, 600f, 176f);
        sentuhCoba = Tombol(coba, ulangi);
        Tulis("Teks", tombolCoba, "COBA LAGI!", 0f, 4f, 66f, Krem, true);

        // total koin; koin dari level ini sudah masuk saldo, jadi hitungannya mulai dari saldo sebelumnya
        papanKoin = Kotak("Papan_Koin", panggung, 1710f, 96f, 290f, 90f);
        Anak("Papan", papanKoin, Muat("Pil_Koin_Hasil"), 0f, 0f, 290f, 90f);
        Anak("Koin", papanKoin, Muat("Koin/Koin_Depan"), -116f, 1f, 106f, 106f);
        teksKoin = Tulis("Angka", papanKoin, (DataLevel.Koin - koin).ToString(), 30f, 1f, 48f, Krem, true);
        teksTambah = Tulis("Tambah", papanKoin, "+" + koin, 30f, -84f, 52f, Emas, true);

        kilatan = Gambar("Kilatan", transform, null, 960f, 540f, 4000f, 3000f);
        kilatan.color = Color.clear;

        Animasikan(0f);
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

        // layar terguncang dan berkilat merah: saat weker berdering dan saat pita menghantam
        float guncang = Kunci(t, 0f, 1f, 0.65f, 0f, 1.3f, 0f, 1.4f, 0.8f, 1.7f, 0f);
        panggung.anchoredPosition = new Vector2(Mathf.Sin(t * 83f), Mathf.Sin(t * 67f)) * (34f * guncang);
        Color merah = new Color32(0xE0, 0x26, 0x1A, 255);
        merah.a = Kunci(t, 0f, 0.6f, 0.2f, 0f, 0.35f, 0.35f, 0.6f, 0f, 1.25f, 0f, 1.33f, 0.45f, 1.6f, 0f);
        kilatan.color = merah;

        sinar.localRotation = Quaternion.Euler(0f, 0f, -4f * t);

        // weker berdering, lalu retak dan miring
        float putar = t < 0.9f ? Mathf.Sin(t * 42f) * 18f * (1f - 0.3f * t) : Kunci(t, 0.9f, 0f, 1f, 0f, 1.25f, -19f, 1.4f, -14f);
        weker.localRotation = Quaternion.Euler(0f, 0f, putar);
        weker.anchoredPosition = new Vector2(0f, 308f - Kunci(t, 1f, 0f, 1.25f, 37f, 1.4f, 23f));
        retak.enabled = t >= 1f;

        Skala(pita, t < 1.25f ? 0f : Kunci(t, 1.25f, 2.6f, 1.5f, 0.9f, 1.65f, 1.05f, 1.75f, 1f));

        // bar naik lalu mentok sebelum bendera
        bar.gameObject.SetActive(t >= 1.9f);
        float penuh = porsi * Kunci(t, 2f, 0f, 2.55f, 1.1f, 2.7f, 1f);
        isiPotong.sizeDelta = new Vector2(718f * Mathf.Clamp01(penuh), 58f);

        float denyutKurang = t > 3.2f ? 1f + 0.05f * Mathf.Max(0f, Mathf.Sin((t - 3.2f) * 4.5f)) : 1f;
        Skala(kurang, t < 2.7f ? 0f : Kunci(t, 2.7f, 1.7f, 2.95f, 1f) * denyutKurang);

        // papan koin turun, "+koin" meletup di bawahnya lalu terbang masuk, total pun bertambah
        papanKoin.anchoredPosition = new Vector2(750f, 444f + Kunci(t, 2.95f, 240f, 3.25f, -17f, 3.4f, 0f));
        bool terbang = koin > 0 && t >= 3.45f && t < 4.2f;
        teksTambah.enabled = terbang;
        if (terbang)
        {
            teksTambah.rectTransform.anchoredPosition = new Vector2(30f, Kunci(t, 3.45f, -100f, 3.65f, -84f, 3.9f, -84f, 4.2f, 0f));
            Skala(teksTambah.rectTransform, Kunci(t, 3.45f, 0f, 3.65f, 1.25f, 3.75f, 1f, 3.95f, 1f, 4.2f, 0.5f));
        }
        float masuk = Mathf.Clamp01((t - 4.15f) / 0.55f);
        teksKoin.text = (DataLevel.Koin - koin + Mathf.RoundToInt(koin * masuk)).ToString();
        Skala(papanKoin, koin > 0 ? Kunci(t, 4.15f, 1f, 4.28f, 1.16f, 4.5f, 1f) : 1f);

        // tombol
        float muncul = t < 3.25f ? 0f : Kunci(t, 3.25f, 0.4f, 3.45f, 1.12f, 3.6f, 1f);
        float halus = 1f - Mathf.Exp(-20f * dt);
        float denyut = 1f + 0.07f * Mathf.Max(0f, Mathf.Sin(t * 9f)) * (Mathf.Repeat(t, 1.4f) < 0.7f ? 1f : 0f);
        skalaRumah = Mathf.Lerp(skalaRumah, Reaksi(sentuhRumah, 1.1f, 1f), halus);
        skalaCoba = Mathf.Lerp(skalaCoba, Reaksi(sentuhCoba, 1.12f, denyut), halus);
        Skala(tombolRumah, muncul * skalaRumah);
        Skala(tombolCoba, muncul * skalaCoba);
    }

    internal static float Reaksi(SentuhTombol s, float besarSentuh, float biasa)
    {
        if (s.Ditekan) return 0.93f;
        return s.Disentuh ? besarSentuh : biasa;
    }

    internal static void Skala(RectTransform rt, float s) { rt.localScale = new Vector3(s, s, 1f); }

    // Nilai di antara titik-titik (waktu, nilai) yang berurutan.
    internal static float Kunci(float t, params float[] titik)
    {
        if (t <= titik[0]) return titik[1];
        for (int i = 2; i < titik.Length; i += 2)
        {
            if (t > titik[i]) continue;
            float x = Mathf.InverseLerp(titik[i - 2], titik[i], t);
            return Mathf.Lerp(titik[i - 1], titik[i + 1], x * x * (3f - 2f * x));
        }
        return titik[titik.Length - 1];
    }

    // ---------- pembantu ----------
    internal static Sprite Muat(string nama)
    {
        Texture2D tex = Resources.Load<Texture2D>(nama.Contains("/") ? nama : "Kalah/" + nama);
        if (tex == null) return null;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
    }

    // Posisi = titik tengah pada rancangan 1920x1080 (sumbu y ke bawah).
    internal static RectTransform Kotak(string nama, Transform induk, float x, float y, float lebar, float tinggi)
    {
        RectTransform rt = (RectTransform)new GameObject(nama, typeof(RectTransform)).transform;
        rt.SetParent(induk, false);
        rt.sizeDelta = new Vector2(lebar, tinggi);
        rt.anchoredPosition = new Vector2(x - 960f, 540f - y);
        return rt;
    }

    internal static Image Gambar(string nama, Transform induk, Sprite sprite, float x, float y, float lebar, float tinggi)
    {
        Image img = Kotak(nama, induk, x, y, lebar, tinggi).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    internal static Image Anak(string nama, Transform induk, Sprite sprite, float geserX, float geserY, float lebar, float tinggi)
    {
        Image img = Gambar(nama, induk, sprite, 960f, 540f, lebar, tinggi);
        img.rectTransform.anchoredPosition = new Vector2(geserX, geserY);
        return img;
    }

    TMP_Text Tulis(string nama, Transform induk, string isi, float geserX, float geserY, float ukuran, Color warna, bool garis)
    {
        RectTransform rt = Kotak(nama, induk, 960f, 540f, 900f, ukuran * 1.3f);
        rt.anchoredPosition = new Vector2(geserX, geserY);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = isi;
        t.fontSize = ukuran;
        t.color = warna;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        if (garis && garisKrem != null)
        {
            t.fontSharedMaterial = garisKrem;
            if (warna == Krem) t.color = Color.white;   // warna kremnya sudah ada di bahan hurufnya
        }
        else if (garis)
        {
            t.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.15f);
            t.outlineColor = Tinta;
            t.outlineWidth = 0.22f;
        }
        return t;
    }

    internal static SentuhTombol Tombol(Image img, UnityAction aksi)
    {
        img.raycastTarget = true;
        Button b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(aksi);
        return img.gameObject.AddComponent<SentuhTombol>();
    }
}
