using TMPro;
using UnityEngine;

// Strip atas permainan: papan koin, waktu, dan bendera.
// Cara pakai: klik Tools > Pasang Strip Atas di Scene. Semua bagiannya muncul di Scene view
// sebagai objek biasa (HUD_Atas), jadi bisa kamu geser-geser langsung, lalu simpan scene seperti biasa.
// Kalau belum dipasang di scene, strip dibuat otomatis saat Play dengan susunan bawaan.
//  - Bar waktu berubah warna: hijau (masih banyak), kuning (pertengahan), merah (tinggal sedikit).
//  - Ikon jam terpisah dari bar dan bergetar saat waktu hampir habis.
//  - Ikon koin berputar saat koin masuk, ikon bendera bergoyang saat poin bertambah.
public class HudAtas : MonoBehaviour
{
    // Warna bar waktu
    static readonly Color Hijau = new Color32(0x54, 0xB1, 0x42, 255);
    static readonly Color Kuning = new Color32(0xED, 0xB6, 0x2F, 255);
    static readonly Color Merah = new Color32(0xE0, 0x45, 0x30, 255);
    static readonly Color Krem = new Color32(0xFC, 0xF5, 0xE5, 255);

    // Ukuran gambar (satuan dunia, 200 piksel = 1)
    const float LebarPil = 2.0f;
    const float LebarWaktu = 5.0f;
    const float TinggiIsi = 0.29f;
    const float IsiMulaiX = 0.50f;     // jarak awal bar isi dari tepi kiri bingkai waktu
    const float IsiMaksLebar = 4.30f;  // lebar bar isi saat penuh
    const float JarakTepi = 0.30f;
    // Ikon koin dan bendera dikecilkan saat game berjalan (1 = ukuran seperti di Scene).
    const float KecilkanIkon = 0.75f;
    // Letak papan koin: sejajar dengan tempat koin mendarat, supaya koin terbang lurus ke atas.
    const float PosisiKoinX = 2.75f;

    // Bagian-bagian yang dibuat Bangun() dan tersimpan di scene.
    [SerializeField] bool dibangun;
    [SerializeField] Transform strip;
    [SerializeField] SpriteRenderer pilKoin;
    [SerializeField] Transform ikonKoin;
    [SerializeField] TextMeshPro teksKoin;
    [SerializeField] SpriteRenderer isi;
    [SerializeField] Transform jam;
    [SerializeField] Transform bendera;
    [SerializeField] TextMeshPro teksBendera;

    public PapanKoin Koin { get; private set; }

    BarWaktu barWaktu;
    BurgerManager manager;
    bool aktif;
    bool waktuSiap;
    int progresTerakhir;
    float angkaBendera;
    float goyangBendera;
    Vector3 skalaJam = Vector3.one;

    // Dipanggil BurgerManager saat Play. Memakai strip yang sudah ada di scene, atau membuatnya sendiri.
    public static HudAtas Pasang()
    {
        Camera kamera = Camera.main;
        if (kamera == null) return null;

        HudAtas h = FindAnyObjectByType<HudAtas>();
        if (h == null)
        {
            GameObject akar = new GameObject("HUD_Atas");
            h = akar.AddComponent<HudAtas>();
            if (!h.Bangun(kamera, null, null))
            {
                Destroy(akar);
                return null;
            }
        }
        else if (!h.dibangun)
        {
            return null;
        }

        h.Mulai(kamera);
        return h;
    }

    void Mulai(Camera kamera)
    {
        // Sembunyikan tampilan lama.
        foreach (string nama in new[] { "Bar_Koin_0", "Bar_Level_Bingkai_0", "Bar_Waktu_Bingkai_0", "Bar_Waktu_Isi_0" })
        {
            GameObject lama = GameObject.Find(nama);
            if (lama != null)
            {
                SpriteRenderer r = lama.GetComponent<SpriteRenderer>();
                if (r != null) r.enabled = false;
            }
        }
        GameObject teksLama = GameObject.Find("Teks_Target");
        if (teksLama != null) teksLama.SetActive(false);

        AturLebarStrip(kamera);
        skalaJam = jam.localScale;
        if (ikonKoin != null) ikonKoin.localScale *= KecilkanIkon;
        if (bendera != null) bendera.localScale *= KecilkanIkon;
        Koin = PapanKoin.Dari(pilKoin, ikonKoin, teksKoin);
        Koin.AturSaldo(DataLevel.Koin);   // papan atas menampilkan semua koin yang dimiliki
        aktif = true;
    }

    void AturLebarStrip(Camera kamera)
    {
        SpriteRenderer sr = strip != null ? strip.GetComponent<SpriteRenderer>() : null;
        if (sr == null || sr.sprite == null) return;
        float lebarLayar = kamera.orthographicSize * kamera.aspect;
        float lebarStrip = sr.sprite.bounds.size.x;
        strip.localScale = new Vector3(Mathf.Max(1f, 2f * lebarLayar / lebarStrip * 1.02f), 1f, 1f);
    }

    // Membuat semua bagian strip (dipakai juga oleh menu Tools di editor).
    public bool Bangun(Camera kamera, TMP_FontAsset font, Material bahan)
    {
        Sprite sStrip = Resources.Load<Sprite>("Hud/Hud_Strip");
        Sprite sPilKoin = Resources.Load<Sprite>("Hud/Pil_Koin");
        Sprite sPilBendera = Resources.Load<Sprite>("Hud/Pil_Bendera");
        Sprite sBingkai = Resources.Load<Sprite>("Hud/Bingkai_Waktu");
        Sprite sIsi = Resources.Load<Sprite>("Hud/Isi_Waktu");
        Sprite sJam = Resources.Load<Sprite>("Hud/Ikon_Jam");
        Sprite sBendera = Resources.Load<Sprite>("Hud/Ikon_Bendera");
        Sprite sKoin = Resources.Load<Sprite>("Koin/Koin_Depan");
        if (sStrip == null || sPilKoin == null || sPilBendera == null || sBingkai == null ||
            sIsi == null || sJam == null || sBendera == null || sKoin == null)
            return false;

        // Pakai lapisan gambar yang sama dengan item di meja supaya urutan tampilnya benar.
        int lapisan = 0;
        GameObject acuan = GameObject.Find("ASET_ROTI_BAWAH");
        if (acuan != null && acuan.GetComponent<SpriteRenderer>() != null)
            lapisan = acuan.GetComponent<SpriteRenderer>().sortingLayerID;

        Transform grupKoin = Grup("Grup_Koin");
        Transform grupWaktu = Grup("Grup_Waktu");
        Transform grupBendera = Grup("Grup_Bendera");

        float tinggi = kamera.orthographicSize;
        float lebarLayar = tinggi * kamera.aspect;
        Vector3 pusat = kamera.transform.position;
        float atas = pusat.y + tinggi;
        float yc = atas - 0.46f;
        float z = 0f;

        // Strip
        SpriteRenderer sr = Buat("Strip", sStrip, new Vector3(pusat.x, atas, z), lapisan, 100, transform);
        strip = sr.transform;
        AturLebarStrip(kamera);

        // Koin: papan koin di strip atas, tepat di atas tempat koin mendarat di meja.
        float xKoin = pusat.x + PosisiKoinX;
        pilKoin = Buat("Papan_Koin", sPilKoin, new Vector3(xKoin, yc, z), lapisan, 110, grupKoin);
        SpriteRenderer ik = Buat("Ikon_Koin", sKoin, new Vector3(xKoin - LebarPil * 0.5f + 0.23f, yc, z), lapisan, 120, grupKoin);
        ik.transform.localScale = Vector3.one * 0.71f;
        ikonKoin = ik.transform;
        teksKoin = BuatTeks("Teks_Koin", new Vector3(xKoin - LebarPil * 0.5f + 1.14f, yc + 0.01f, z), lapisan, 130, grupKoin, LebarPil * 0.72f, font, bahan);
        teksKoin.text = "0";

        // Waktu (kiri atas)
        float xWaktu = pusat.x - lebarLayar + JarakTepi + LebarWaktu * 0.5f;
        float kiriWaktu = xWaktu - LebarWaktu * 0.5f;
        Buat("Bingkai_Waktu", sBingkai, new Vector3(xWaktu, yc, z), lapisan, 110, grupWaktu);
        isi = Buat("Isi_Waktu", sIsi, new Vector3(kiriWaktu + IsiMulaiX, yc + 0.01f, z), lapisan, 120, grupWaktu);
        isi.drawMode = SpriteDrawMode.Sliced;
        isi.size = new Vector2(IsiMaksLebar, TinggiIsi);
        isi.color = Hijau;
        SpriteRenderer ikonJam = Buat("Ikon_Jam", sJam, new Vector3(kiriWaktu + 0.23f, yc + 0.02f, z), lapisan, 130, grupWaktu);
        ikonJam.transform.localScale = Vector3.one * 1.05f;
        jam = ikonJam.transform;

        // Bendera (kanan atas)
        float xBendera = pusat.x + lebarLayar - JarakTepi - LebarPil * 0.5f;
        Buat("Papan_Bendera", sPilBendera, new Vector3(xBendera, yc, z), lapisan, 110, grupBendera);
        SpriteRenderer ikonBendera = Buat("Ikon_Bendera", sBendera, new Vector3(xBendera - LebarPil * 0.5f + 0.23f, yc + 0.02f, z), lapisan, 120, grupBendera);
        bendera = ikonBendera.transform;
        teksBendera = BuatTeks("Teks_Bendera", new Vector3(xBendera - LebarPil * 0.5f + 1.14f, yc + 0.01f, z), lapisan, 130, grupBendera, LebarPil * 0.72f, font, bahan);
        teksBendera.text = "0/0";

        dibangun = true;
        return true;
    }

    Transform Grup(string nama)
    {
        GameObject g = new GameObject(nama);
        g.transform.SetParent(transform, false);
        return g.transform;
    }

    static SpriteRenderer Buat(string nama, Sprite sprite, Vector3 posisi, int lapisan, int urutan, Transform induk)
    {
        GameObject go = new GameObject(nama);
        go.transform.SetParent(induk, false);
        go.transform.position = posisi;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = lapisan;
        sr.sortingOrder = urutan;
        return sr;
    }

    // Tulisan Lilita krem bergaris (font yang sama di angka bendera dan koin).
    static TextMeshPro BuatTeks(string nama, Vector3 posisi, int lapisan, int urutan, Transform induk, float lebar,
                                TMP_FontAsset font, Material bahan)
    {
        GameObject go = new GameObject(nama);
        go.transform.SetParent(induk, false);
        go.transform.position = posisi;

        TextMeshPro t = go.AddComponent<TextMeshPro>();
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = false;
        t.fontSize = 3.4f;
        t.rectTransform.sizeDelta = new Vector2(lebar, 0.5f);
        t.rectTransform.position = posisi;

        if (font == null)
        {
            foreach (TMP_FontAsset f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                if (f.name.StartsWith("LilitaOne")) { font = f; break; }
        }
        if (bahan == null && font != null)
        {
            foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
                if (m.name == "LilitaOne - Krem Garis") { bahan = m; break; }
        }
        if (font != null) t.font = font;
        if (font != null && bahan != null) t.fontSharedMaterial = bahan;
        t.color = Krem;

        MeshRenderer mr = t.GetComponent<MeshRenderer>();
        mr.sortingLayerID = lapisan;
        mr.sortingOrder = urutan;
        return t;
    }

    void Update()
    {
        if (!aktif) return;

        if (barWaktu == null) barWaktu = FindAnyObjectByType<BarWaktu>();
        if (manager == null) manager = FindAnyObjectByType<BurgerManager>();

        // Angka bendera diisi langsung dari semua BarLevel di scene (poin tertinggi dipakai).
        int progres = 0, target = 0;
        foreach (BarLevel b in FindObjectsByType<BarLevel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (b.Total >= progres) progres = b.Total;   // termasuk bonus setelah target
            if (b.target > target) target = b.target;
            b.PasangTeks(null);
        }
        if (progres != progresTerakhir)
        {
            if (progres > progresTerakhir) goyangBendera = 1f;
            progresTerakhir = progres;
        }
        if (angkaBendera > progres) angkaBendera = progres;
        angkaBendera = Mathf.MoveTowards(angkaBendera, progres, 18f * Time.deltaTime);
        int angka = Mathf.FloorToInt(angkaBendera);
        // Melewati target: angka depan hijau, "/target" di belakang tetap warna biasa.
        teksBendera.text = angka > target
            ? "<color=#3DBE4A>" + angka + "</color>/" + target
            : angka + "/" + target;

        UpdateWaktu();
        UpdateBendera();
    }

    void UpdateWaktu()
    {
        if (barWaktu == null || barWaktu.durasiDetik <= 0f) return;

        // BarWaktu baru mengisi sisa waktunya saat Start, tunggu sampai terisi.
        if (!waktuSiap)
        {
            if (barWaktu.SisaWaktu <= 0f) return;
            waktuSiap = true;
        }

        float f = Mathf.Clamp01(barWaktu.SisaWaktu / barWaktu.durasiDetik);

        float lebar = IsiMaksLebar * f;
        isi.enabled = f > 0.004f;
        isi.size = new Vector2(Mathf.Max(lebar, TinggiIsi), TinggiIsi);

        Color warna = WarnaWaktu(f);
        bool berakhir = f <= 0f || (manager != null && manager.Selesai);
        if (f < 0.18f && !berakhir)
        {
            float kilat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f);
            warna = Color.Lerp(warna, Color.white, kilat * 0.35f);
        }
        isi.color = warna;

        // Jam bergetar saat waktu menipis, makin hebat saat hampir habis.
        float sudut = 0f, denyut = 1f;
        if (!berakhir)
        {
            if (f < 0.18f)
            {
                sudut = Mathf.Sin(Time.unscaledTime * 32f) * 11f;
                denyut = 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f));
            }
            else if (f < 0.30f)
            {
                sudut = Mathf.Sin(Time.unscaledTime * 18f) * 5f;
            }
        }
        jam.localRotation = Quaternion.Euler(0f, 0f, sudut);
        jam.localScale = skalaJam * denyut;
    }

    static Color WarnaWaktu(float f)
    {
        if (f > 0.55f) return Hijau;
        if (f > 0.40f) return Color.Lerp(Kuning, Hijau, (f - 0.40f) / 0.15f);
        if (f > 0.28f) return Kuning;
        if (f > 0.18f) return Color.Lerp(Merah, Kuning, (f - 0.18f) / 0.10f);
        return Merah;
    }

    void UpdateBendera()
    {
        if (goyangBendera > 0f)
        {
            goyangBendera = Mathf.MoveTowards(goyangBendera, 0f, 1.6f * Time.deltaTime);
            float sudut = Mathf.Sin((1f - goyangBendera) * Mathf.PI * 6f) * 14f * goyangBendera;
            bendera.localRotation = Quaternion.Euler(0f, 0f, sudut);
        }
        else bendera.localRotation = Quaternion.identity;
    }
}
