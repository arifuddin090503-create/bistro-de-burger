using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tulisan "HARI" di atas kartu level yang terbuka. Untuk hari yang akan dimainkan:
// tulisannya bergoyang, kertas dan nomornya berdenyut, dan kartunya berkilau.
// Dipasang lewat kode oleh PilihLevel saat game berjalan.
public class HiasanHari : MonoBehaviour
{
    const string KataHari = "HARI";     // satu tempat saja, supaya mudah dibuat dua bahasa nanti
    const float TinggiTulisan = 146f;   // di luar kartu, di atas tepi atasnya

    static Sprite gambarKilau;

    // posisi kilau di sekeliling kartu, ukuran, dan giliran berkedipnya
    static readonly Vector3[] Titik =
    {
        new Vector3(-82f, 92f, 46f), new Vector3(86f, 40f, 34f), new Vector3(-90f, -22f, 30f),
        new Vector3(74f, -78f, 42f), new Vector3(-44f, -96f, 26f), new Vector3(40f, 106f, 28f)
    };

    RectTransform tulisan;
    RectTransform nomor;
    RectTransform[] kilau;
    bool aktif;
    RectTransform kertas;

    // Menghapus hiasan lama, lalu memasang yang sesuai keadaan kartu sekarang.
    public static void Atur(KartuLevel k, Material gaya, bool terbuka, bool hariIni)
    {
        if (k.kartu == null || k.teksNomor == null) return;

        HiasanHari lama = k.kartu.GetComponent<HiasanHari>();
        if (lama != null) lama.Lepas();
        if (!terbuka) return;

        k.kartu.gameObject.AddComponent<HiasanHari>().Pasang(k, gaya, hariIni);
    }

    void Pasang(KartuLevel k, Material gaya, bool hariIni)
    {
        aktif = hariIni;
        nomor = k.teksNomor.rectTransform;

        // wadah berisi bayangan (di belakang) dan tulisannya (di depan)
        GameObject go = new GameObject("Tulisan_Hari", typeof(RectTransform));
        tulisan = (RectTransform)go.transform;
        tulisan.SetParent(transform, false);
        tulisan.sizeDelta = new Vector2(200f, 50f);
        tulisan.anchoredPosition = new Vector2(0f, TinggiTulisan);

        float ukuran = hariIni ? 46f : 36f;
        Color depan = hariIni ? (Color)new Color32(0xFF, 0xCE, 0x3A, 255) : Color.white;   // emas untuk hari ini
        Color bayang = new Color32(0x3A, 0x17, 0x09, 140);
        Tulis("Bayangan", k.teksNomor.font, gaya, ukuran, bayang, new Vector2(4f, -6f));
        Tulis("Depan", k.teksNomor.font, gaya, ukuran, depan, Vector2.zero);
        if (!hariIni) return;
        PasangKertas();

        kilau = new RectTransform[Titik.Length];
        for (int i = 0; i < Titik.Length; i++)
        {
            GameObject b = new GameObject("Kilau_" + i, typeof(RectTransform), typeof(Image));
            kilau[i] = (RectTransform)b.transform;
            kilau[i].SetParent(transform, false);
            kilau[i].anchoredPosition = new Vector2(Titik[i].x, Titik[i].y);
            kilau[i].sizeDelta = new Vector2(Titik[i].z, Titik[i].z);
            kilau[i].localScale = Vector3.zero;

            Image img = b.GetComponent<Image>();
            img.sprite = GambarKilau();
            img.raycastTarget = false;
        }
    }

    // Salinan kertas kartu (Resources/Level/Kertas_Hari) yang bisa berdenyut sendiri.
    void PasangKertas()
    {
        Texture2D tex = Resources.Load<Texture2D>("Level/Kertas_Hari");
        if (tex == null) return;

        GameObject go = new GameObject("Kertas_Denyut", typeof(RectTransform), typeof(Image));
        kertas = (RectTransform)go.transform;
        kertas.SetParent(transform, false);
        kertas.SetAsFirstSibling();   // di bawah nomor dan bintang

        Vector2 ukuranKartu = ((RectTransform)transform).rect.size;
        kertas.pivot = new Vector2(0.5f, 0.593f);   // tengah kertas
        kertas.sizeDelta = ukuranKartu;
        kertas.anchoredPosition = new Vector2(0f, (kertas.pivot.y - 0.5f) * ukuranKartu.y);

        Image img = go.GetComponent<Image>();
        img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        img.raycastTarget = false;
    }

    void Tulis(string nama, TMP_FontAsset font, Material gaya, float ukuran, Color warna, Vector2 geser)
    {
        GameObject go = new GameObject(nama, typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(tulisan, false);
        rt.sizeDelta = tulisan.sizeDelta;
        rt.anchoredPosition = geser;

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        if (gaya != null) t.fontSharedMaterial = gaya;
        t.text = KataHari;
        t.fontSize = ukuran;
        t.color = warna;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
    }

    void Lepas()
    {
        if (tulisan != null) Destroy(tulisan.gameObject);
        if (kilau != null)
            foreach (RectTransform r in kilau)
                if (r != null) Destroy(r.gameObject);
        if (nomor != null) nomor.localScale = Vector3.one;
        if (kertas != null) Destroy(kertas.gameObject);
        enabled = false;
        DestroyImmediate(this);
    }

    void Update()
    {
        if (!aktif) return;
        float w = Time.unscaledTime;

        // "HARI" naik turun sambil miring ke kiri dan kanan
        tulisan.anchoredPosition = new Vector2(0f, TinggiTulisan + Mathf.Sin(w * 5f) * 4f);
        tulisan.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(w * 3.2f) * 7f);

        // kertas dan nomornya berdenyut dua kali seperti detak, lalu jeda
        float d = Mathf.Repeat(w, 1.2f);
        float denyut = Detak(d, 0.05f) + 0.65f * Detak(d, 0.35f);
        if (kertas != null) kertas.localScale = Vector3.one * (1f + 0.09f * denyut);
        nomor.localScale = Vector3.one * (1f + 0.14f * denyut);

        for (int i = 0; i < kilau.Length; i++)
        {
            float f = Mathf.Repeat(w * 0.8f + i * 0.37f, 1f);
            float besar = Mathf.Max(0f, Mathf.Sin(f * Mathf.PI * 1.8f));
            kilau[i].localScale = Vector3.one * (besar * besar);
            kilau[i].localRotation = Quaternion.Euler(0f, 0f, f * 90f);
        }
    }

    static float Detak(float waktu, float mulai)
    {
        float t = (waktu - mulai) / 0.28f;
        return t > 0f && t < 1f ? Mathf.Sin(t * Mathf.PI) : 0f;
    }

    // Bintang empat ujung digambar lewat kode: putih di tengah, emas di tepi.
    static Sprite GambarKilau()
    {
        if (gambarKilau != null) return gambarKilau;

        const int n = 96;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color emas = new Color32(0xFF, 0xC4, 0x2E, 255);
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / n * 2f - 1f);
                float v = Mathf.Abs((y + 0.5f) / n * 2f - 1f);
                float r = Mathf.Sqrt(u) + Mathf.Sqrt(v);   // 1 = tepi bintang
                Color c = Color.Lerp(Color.white, emas, Mathf.InverseLerp(0.45f, 0.95f, r));
                c.a = Mathf.Clamp01((1.08f - r) / 0.16f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        gambarKilau = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return gambarKilau;
    }
}
