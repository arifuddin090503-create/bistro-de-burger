using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Pengaturan suara bergaya slider (pilihan A): dua baris, "Efek Suara" dan "Musik".
// Dibuat lewat kode di dalam jendela Pengaturan di lobi. Gambar ada di Resources/Pengaturan.
public class PengaturanSuara : MonoBehaviour
{
    // Titik tengah dan ukuran memakai rancangan 1920x1080 (sumbu y ke bawah), seperti jendela lobi.
    const float KiriBar = 940f, LebarBar = 500f, LebarIsi = 475f;
    const float LabelX = 690f, IkonX = 600f, AngkaX = 1320f;

    class Baris
    {
        public Image ikon, isi;
        public RectTransform kenop;
        public TMP_Text angka;
        public Sprite hidup, mati;
        public System.Func<float> ambil;
        public System.Action<float> atur;
    }

    readonly System.Collections.Generic.List<Baris> baris = new System.Collections.Generic.List<Baris>();

    public static void Pasang(GameObject jendela, TMP_FontAsset font)
    {
        if (jendela == null || jendela.GetComponentInChildren<PengaturanSuara>(true) != null) return;
        Sprite bingkai = LayarKalah.Muat("Kalah/Bar_Bingkai");
        Sprite isiBar = LayarKalah.Muat("Kalah/Bar_Isi");
        Sprite kenop = LayarKalah.Muat("Pengaturan/Kenop");
        if (bingkai == null || isiBar == null || kenop == null) { Debug.LogWarning("PengaturanSuara: gambar belum lengkap."); return; }

        PengaturanSuara p = new GameObject("Pengaturan_Suara", typeof(RectTransform)).AddComponent<PengaturanSuara>();
        p.transform.SetParent(jendela.transform, false);
        ((RectTransform)p.transform).anchoredPosition = Vector2.zero;

        Material garis = null;
        foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
            if (m.name == "LilitaOne - Krem Garis") { garis = m; break; }
        if (font == null) font = TMP_Settings.defaultFontAsset;

        p.Tambah("EFEK SUARA", 470f, "Ikon_Suara", bingkai, isiBar, kenop, font, garis, () => Suara.Volume, v => Suara.Volume = v, true);
        p.Tambah("MUSIK", 620f, "Ikon_Musik", bingkai, isiBar, kenop, font, garis, () => Suara.VolumeMusik, v => Suara.VolumeMusik = v, false);
    }

    void Tambah(string nama, float y, string berkas, Sprite bingkai, Sprite isiBar, Sprite kenop,
                TMP_FontAsset font, Material garis, System.Func<float> ambil, System.Action<float> atur, bool bunyiContoh)
    {
        Baris b = new Baris { ambil = ambil, atur = atur };
        b.hidup = LayarKalah.Muat("Pengaturan/" + berkas);
        b.mati = LayarKalah.Muat("Pengaturan/" + berkas + "_Mati");
        b.ikon = LayarKalah.Gambar("Ikon", transform, b.hidup, IkonX, y, 130f, 130f);

        Tulis("Label", nama, LabelX + 300f, y - 42f, 300f * 2f, 50f, 46f, TextAlignmentOptions.Left, font, garis);

        LayarKalah.Gambar("Bingkai", transform, bingkai, KiriBar, y + 22f, LebarBar, LebarBar / 756f * 96f);
        b.isi = LayarKalah.Gambar("Isi", transform, isiBar, KiriBar, y + 22f, LebarIsi, 38f);
        b.isi.type = Image.Type.Filled;
        b.isi.fillMethod = Image.FillMethod.Horizontal;
        b.isi.fillOrigin = 0;

        b.kenop = LayarKalah.Gambar("Kenop", transform, kenop, KiriBar, y + 22f, 62f, 62f).rectTransform;
        b.angka = Tulis("Angka", "", AngkaX, y + 22f, 200f, 50f, 42f, TextAlignmentOptions.Center, font, garis);

        // area sentuh lebih besar dari bar supaya mudah digeser
        Image area = LayarKalah.Gambar("Area_Geser", transform, null, KiriBar, y + 22f, LebarBar + 90f, 110f);
        area.color = new Color(1f, 1f, 1f, 0f);
        area.raycastTarget = true;
        GeserBar g = area.gameObject.AddComponent<GeserBar>();
        g.area = area.rectTransform;
        g.saatUbah = f => { b.atur(f); Segarkan(b); };
        g.saatLepas = () => { PlayerPrefs.Save(); if (bunyiContoh) Suara.Klik(); };

        baris.Add(b);
        Segarkan(b);
    }

    TMP_Text Tulis(string nama, string isi, float x, float y, float lebar, float tinggi, float ukuran,
                   TextAlignmentOptions rata, TMP_FontAsset font, Material garis)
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
        if (garis != null) { t.fontSharedMaterial = garis; t.color = Color.white; }
        else t.color = new Color32(0xFC, 0xF5, 0xE5, 255);
        return t;
    }

    void Segarkan(Baris b)
    {
        float v = Mathf.Clamp01(b.ambil());
        b.isi.fillAmount = v;
        b.isi.enabled = v > 0.001f;
        Vector2 p = b.kenop.anchoredPosition;
        p.x = (KiriBar - LebarIsi / 2f + LebarIsi * v) - 960f;
        b.kenop.anchoredPosition = p;
        b.angka.text = Mathf.RoundToInt(v * 100f) + "%";
        if (b.mati != null) b.ikon.sprite = v <= 0.001f ? b.mati : b.hidup;
    }

    void OnEnable()
    {
        foreach (Baris b in baris) Segarkan(b);   // nilai tersimpan ikut tampil tiap jendela dibuka
    }

    // Klik atau seret di bar: nilai mengikuti posisi kursor.
    class GeserBar : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform area;
        public System.Action<float> saatUbah;
        public System.Action saatLepas;

        public void OnPointerDown(PointerEventData e) { Ubah(e); }
        public void OnDrag(PointerEventData e) { Ubah(e); }
        public void OnPointerUp(PointerEventData e) { if (saatLepas != null) saatLepas(); }

        void Ubah(PointerEventData e)
        {
            Vector2 lokal;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out lokal)) return;
            float f = Mathf.Clamp01((lokal.x + LebarIsi / 2f) / LebarIsi);
            f = Mathf.Round(f * 20f) / 20f;   // loncat per 5 persen supaya mudah tepat di 0 dan 100
            if (saatUbah != null) saatUbah(f);
        }
    }
}
