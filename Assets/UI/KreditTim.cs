using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Isi jendela Kredit di lobi: daftar pembuat, peran, nama studio, dan program asalnya.
// Dibuat lewat kode di dalam jendela Kredit. Ubah daftar di bawah kalau ada yang perlu diganti.
public class KreditTim : MonoBehaviour
{
    static readonly string[,] Orang =
    {
        { "Hanifah Chandra Kurniawati", "Game Artist" },
        { "Budi Wijaya", "Programmer" },
        { "Mahesa Hadi Wijaya", "Programmer" },
        { "Arifuddin", "Programmer & Game Artist" },
    };
    const string Studio = "Studio One (GameDev)";
    const string Program = "Infinite Learning  |  Program Developer Game Batch 11";
    const string Alat = "Dibuat dengan Unity";

    const float Kiri = 530f, Kanan = 1390f, LebarGaris = 860f;

    public static void Pasang(GameObject jendela, TMP_FontAsset font)
    {
        if (jendela == null || jendela.GetComponentInChildren<KreditTim>(true) != null) return;

        KreditTim k = new GameObject("Kredit_Tim", typeof(RectTransform)).AddComponent<KreditTim>();
        k.transform.SetParent(jendela.transform, false);
        ((RectTransform)k.transform).anchoredPosition = Vector2.zero;

        Material garis = null;
        foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
            if (m.name == "LilitaOne - Krem Garis") { garis = m; break; }
        if (font == null) font = TMP_Settings.defaultFontAsset;

        // tombol TUTUP turun sedikit dan mengecil supaya daftar muat di dalam panel
        Transform tutup = jendela.transform.Find("Tombol_Tutup");
        if (tutup != null)
        {
            ((RectTransform)tutup).anchoredPosition = new Vector2(0f, 540f - 806f);
            tutup.localScale = new Vector3(0.8f, 0.8f, 1f);
        }

        k.Susun(font, garis);
    }

    void Susun(TMP_FontAsset font, Material garis)
    {
        Color cokelat = new Color32(0x3A, 0x17, 0x09, 255);
        Color terakota = new Color32(0xA6, 0x60, 0x34, 255);
        Sprite titik = BuatGarisTitik();

        Tulis("Judul_Daftar", "DIBUAT OLEH", 960f, 388f, 600f, 40f, TextAlignmentOptions.Center, font, null, terakota);

        for (int i = 0; i < Orang.GetLength(0); i++)
        {
            float y = 440f + i * 52f;
            Tulis("Nama_" + i, Orang[i, 0], Kiri + 450f, y, 900f, 56f, TextAlignmentOptions.Left, font, garis, Color.white, 46f);
            Tulis("Peran_" + i, Orang[i, 1], Kanan - 300f, y + 3f, 600f, 40f, TextAlignmentOptions.Right, font, null, cokelat, 32f);
            Image g = LayarKalah.Gambar("Garis_" + i, transform, titik, 960f, y + 28f, LebarGaris, 8f);
            g.raycastTarget = false;
        }

        Tulis("Studio", Studio, 960f, 654f, 900f, 60f, TextAlignmentOptions.Center, font, garis, Color.white, 50f);
        Tulis("Program", Program, 960f, 696f, 900f, 40f, TextAlignmentOptions.Center, font, null, cokelat, 28f);
        Tulis("Alat", Alat, 960f, 728f, 900f, 34f, TextAlignmentOptions.Center, font, null, terakota, 24f);
    }

    TMP_Text Tulis(string nama, string isi, float x, float y, float lebar, float tinggi, TextAlignmentOptions rata,
                   TMP_FontAsset font, Material garis, Color warna, float ukuran = 30f)
    {
        RectTransform rt = LayarKalah.Kotak(nama, transform, x, y, lebar, tinggi);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = isi;
        t.fontSize = ukuran;
        t.alignment = rata;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        t.color = warna;
        if (garis != null) t.fontSharedMaterial = garis;
        return t;
    }

    // Garis putus-putus tipis di bawah tiap baris nama.
    static Sprite BuatGarisTitik()
    {
        const int W = 860, H = 8, Jarak = 14;
        Color32[] piksel = new Color32[W * H];
        for (int i = 0; i < piksel.Length; i++) piksel[i] = new Color32(166, 96, 52, 0);
        for (int cx = 4; cx < W; cx += Jarak)
            for (int y = 0; y < H; y++)
                for (int x = cx - 3; x <= cx + 3; x++)
                {
                    if (x < 0 || x >= W) continue;
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx + 0.5f, H / 2f));
                    if (d <= 3f) piksel[y * W + x] = new Color32(166, 96, 52, 95);
                }
        Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.SetPixels32(piksel);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
    }
}
