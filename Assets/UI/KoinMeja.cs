using System.Collections;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Penghitung koin di papan koin (objek Bar_Koin_0): angka berjalan naik dan papannya membal
// setiap ada koin yang masuk. Dibuat otomatis oleh BurgerManager, tidak perlu dipasang manual.
public class PapanKoin : MonoBehaviour
{
    public const string NamaPapan = "Bar_Koin_0";

    SpriteRenderer papan;
    TextMeshPro teks;
    Transform ikon;      // ikon koin yang terpisah dari papan (kalau ada), berputar saat koin masuk
    Vector3 skalaIkon;
    bool dariHud;        // true = teks dan ikon dibuat oleh HudAtas
    float putar;
    Vector3 skalaAwal;
    int nilaiAsli;       // koin yang sudah masuk
    float nilaiTampil;   // angka yang sedang berjalan naik
    float membal;
    Vector3 teksSkala;
    bool teksSkalaAda;

    // Dipakai HudAtas: papan, teks, dan ikon sudah dibuat di luar.
    public static PapanKoin Dari(SpriteRenderer pil, Transform ikonKoin, TextMeshPro teksKoin)
    {
        PapanKoin p = pil.gameObject.GetComponent<PapanKoin>();
        if (p == null) p = pil.gameObject.AddComponent<PapanKoin>();
        p.ikon = ikonKoin;
        p.skalaIkon = ikonKoin != null ? ikonKoin.localScale : Vector3.one;
        p.teks = teksKoin;
        p.dariHud = true;
        return p;
    }

    // Titik tempat koin terbang masuk (ikon koin di kiri papan).
    public Vector3 TitikMasuk
    {
        get
        {
            if (ikon != null) return ikon.position;
            Bounds b = papan.bounds;
            return new Vector3(b.min.x + b.size.x * 0.12f, b.center.y, transform.position.z);
        }
    }

    public static PapanKoin Pasang()
    {
        GameObject go = GameObject.Find(NamaPapan);
        if (go == null) return null;
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr == null) return null;
        PapanKoin p = go.GetComponent<PapanKoin>();
        if (p == null) p = go.AddComponent<PapanKoin>();
        return p;
    }

    void Awake()
    {
        papan = GetComponent<SpriteRenderer>();
        skalaAwal = transform.localScale;
    }

    void Start()
    {
        if (dariHud) return;
        Bounds b = papan.bounds;

        GameObject go = new GameObject("Teks_KoinPapan");
        go.transform.SetParent(transform, true);
        go.transform.position = new Vector3(b.min.x + b.size.x * 0.585f, b.min.y + b.size.y * 0.53f, transform.position.z);
        go.transform.localScale = Vector3.one;

        teks = go.AddComponent<TextMeshPro>();
        teks.text = "0";
        teks.alignment = TextAlignmentOptions.Center;
        teks.textWrappingMode = TextWrappingModes.NoWrap;
        teks.enableAutoSizing = false;
        teks.fontSize = 3.4f;   // ukuran sama dengan angka bendera (36 piksel di canvas = sekitar 0,33 satuan dunia)
        teks.rectTransform.sizeDelta = new Vector2(b.size.x * 0.65f, b.size.y * 0.5f);
        teks.rectTransform.position = go.transform.position;

        // Font Lilita cokelat tua, sama seperti angka koin di menu level.
        TMP_FontAsset font = null;
        foreach (TMP_FontAsset f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            if (f.name.StartsWith("LilitaOne")) { font = f; break; }
        if (font != null)
        {
            teks.font = font;
            foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
                if (m.name == "LilitaOne - Cokelat") { teks.fontSharedMaterial = m; break; }
        }
        teks.color = new Color32(0x3A, 0x17, 0x09, 255);

        MeshRenderer mr = teks.GetComponent<MeshRenderer>();
        mr.sortingLayerID = papan.sortingLayerID;
        mr.sortingOrder = papan.sortingOrder + 2;
    }

    // Angka awal papan: koin yang sudah dimiliki sebelum level ini.
    public void AturSaldo(int saldo)
    {
        nilaiAsli = saldo;
        nilaiTampil = saldo;
        if (teks != null) teks.text = saldo.ToString();
    }

    public void Terima(int jumlah)
    {
        nilaiAsli += jumlah;
        membal = 1f;
        putar = 1f;
    }

    void Update()
    {
        if (teks != null && nilaiTampil < nilaiAsli)
        {
            nilaiTampil = Mathf.MoveTowards(nilaiTampil, nilaiAsli, Mathf.Max(30f, (nilaiAsli - nilaiTampil) * 4f) * Time.deltaTime);
            teks.text = Mathf.FloorToInt(nilaiTampil).ToString();
        }

        if (membal > 0f)
        {
            membal = Mathf.MoveTowards(membal, 0f, 3.5f * Time.deltaTime);
            float s = 1f + 0.12f * Mathf.Sin(membal * Mathf.PI);
            transform.localScale = skalaAwal * s;

            // angka koin ikut membesar sebentar
            if (teks != null)
            {
                if (!teksSkalaAda) { teksSkala = teks.transform.localScale; teksSkalaAda = true; }
                teks.transform.localScale = teksSkala * (1f + 0.35f * Mathf.Sin(membal * Mathf.PI));
            }
        }
        else if (teksSkalaAda && teks != null)
        {
            teks.transform.localScale = teksSkala;
            teksSkalaAda = false;
        }

        // Ikon koin berputar (dua putaran) setiap ada koin yang masuk.
        if (ikon != null)
        {
            if (putar > 0f)
            {
                putar = Mathf.MoveTowards(putar, 0f, 2.2f * Time.deltaTime);
                float sudut = (1f - putar) * Mathf.PI * 4f;
                float lebar = Mathf.Cos(sudut);
                float denyut = 1f + 0.18f * Mathf.Sin((1f - putar) * Mathf.PI);
                ikon.localScale = new Vector3(skalaIkon.x * denyut * Mathf.Max(0.12f, Mathf.Abs(lebar)), skalaIkon.y * denyut, skalaIkon.z);
            }
            else ikon.localScale = skalaIkon;
        }
    }
}

// Satu koin: jatuh dari atas ke meja dan memantul, menunggu diklik, lalu terbang masuk ke papan koin.
public class KoinJatuh : MonoBehaviour
{
    static Sprite sDepan, sSisi, sMeja;

    PapanKoin papan;
    int nilai;
    SpriteRenderer sr;
    bool diambil;
    Vector3 posisiMeja;
    BurgerManager manager;

    const float RadiusKlik = 0.8f;
    const float JarakAntarKoin = 0.85f;
    const int MaksKoinDiMeja = 2;

    // Jumlah koin yang menunggu di meja, supaya koin baru tidak menumpuk persis di atas yang lama.
    static int koinDiMeja;
    // Satu klik hanya mengambil satu koin.
    static int frameAmbil = -1;
    bool terhitung;
    int slotKoin;
    static readonly bool[] slotTerisi = new bool[MaksKoinDiMeja];

    void LepasSlot()
    {
        if (!terhitung) return;
        terhitung = false;
        koinDiMeja = Mathf.Max(0, koinDiMeja - 1);
        slotTerisi[slotKoin] = false;
    }

    void OnDestroy()
    {
        LepasSlot();
    }

    bool sudahDihitung;

    // Masih ada koin di meja yang belum diambil (dipakai untuk menunda layar menang).
    public static bool AdaKoinDiMeja { get { return koinDiMeja > 0; } }

    // Saat level berakhir: koin yang belum diambil hilang, koin yang sedang terbang langsung dihitung.
    void Update()
    {
        if (manager == null || !manager.Selesai) return;
        if (diambil && !sudahDihitung)
        {
            sudahDihitung = true;
            manager.TambahKoin(nilai);
            if (papan != null) papan.Terima(nilai);
        }
        Destroy(gameObject);
    }

    static void MuatGambar()
    {
        if (sDepan == null) sDepan = Resources.Load<Sprite>("Koin/Koin_Depan");
        if (sSisi == null) sSisi = Resources.Load<Sprite>("Koin/Koin_Sisi");
        if (sMeja == null) sMeja = Resources.Load<Sprite>("Koin/Koin_Meja");
    }

    public static void Muncul(Vector2 titikMeja, int nilaiKoin, PapanKoin tujuan, BurgerManager pengatur)
    {
        MuatGambar();

        // Meja hanya muat dua koin. Kalau dua koin belum diambil, pesanan berikutnya tidak mengeluarkan koin.
        if (koinDiMeja >= MaksKoinDiMeja) return;

        if (sMeja == null || sDepan == null)
        {
            // Gambar koin belum ada: koin langsung dihitung.
            if (pengatur != null) pengatur.TambahKoin(nilaiKoin);
            if (tujuan != null) tujuan.Terima(nilaiKoin);
            return;
        }

        GameObject go = new GameObject("Koin");
        KoinJatuh k = go.AddComponent<KoinJatuh>();
        k.papan = tujuan;
        k.nilai = nilaiKoin;
        k.manager = pengatur;
        int slot = 0;
        while (slot < MaksKoinDiMeja - 1 && slotTerisi[slot]) slot++;
        slotTerisi[slot] = true;
        k.slotKoin = slot;
        k.posisiMeja = new Vector3(titikMeja.x - slot * JarakAntarKoin, titikMeja.y, 0f);
        koinDiMeja++;
        k.terhitung = true;
        k.StartCoroutine(k.Jalan());
    }

    IEnumerator Jalan()
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        SpriteRenderer acuan = null;
        GameObject roti = GameObject.Find("ASET_ROTI_BAWAH");
        if (roti != null) acuan = roti.GetComponent<SpriteRenderer>();
        if (acuan != null) sr.sortingLayerID = acuan.sortingLayerID;
        sr.sortingOrder = 150;   // di depan strip atas

        // 1. Jatuh dari atas sambil berputar, memantul dua kali.
        Vector3 pos = posisiMeja + new Vector3(0f, 4.2f, 0f);
        float vy = 0f, putar = 0f, tanah = posisiMeja.y;
        int pantulan = 0;
        while (true)
        {
            float dt = Time.deltaTime;
            vy -= 26f * dt;
            pos.y += vy * dt;
            putar += 16f * dt;
            if (pos.y <= tanah)
            {
                pos.y = tanah;
                pantulan++;
                if (pantulan >= 3) break;
                vy = pantulan == 1 ? 5.2f : 2.6f;
            }
            transform.position = pos;
            float lebar = Mathf.Cos(putar);
            sr.sprite = Mathf.Abs(lebar) < 0.22f ? sSisi : sDepan;
            transform.localScale = new Vector3(0.8f * Mathf.Max(0.22f, Mathf.Abs(lebar)), 0.8f, 1f);
            yield return null;
        }

        // 2. Mendarat di meja: berubah jadi koin tergeletak, sedikit gepeng lalu kembali.
        transform.position = posisiMeja;
        sr.sprite = sMeja;
        for (float t = 0f; t < 0.2f; t += Time.deltaTime)
        {
            float s = Mathf.Sin(t / 0.2f * Mathf.PI);
            transform.localScale = new Vector3(1f + 0.18f * s, 1f - 0.16f * s, 1f);
            yield return null;
        }
        transform.localScale = Vector3.one;

        // 3. Menunggu diklik. Koin yang tidak diambil tetap di meja dan tidak dihitung.
        float tunggu = 0f;
        while (!diambil)
        {
            tunggu += Time.deltaTime;
            float denyut = 1f + 0.07f * Mathf.Sin(tunggu * 7f);
            transform.localScale = new Vector3(denyut, denyut, 1f);
            if (manager != null && manager.Selesai) { Destroy(gameObject); yield break; }
            if (DiKlik()) break;
            yield return null;
        }
        diambil = true;
        Suara.Ting();
        LepasSlot();

        // 4. Terbang melengkung ke ikon koin di papan.
        sr.sprite = sDepan;
        Vector3 mulai = transform.position;
        Vector3 tujuan = papan != null ? papan.TitikMasuk : mulai + Vector3.up * 5f;
        Vector3 tengah = (mulai + tujuan) * 0.5f + Vector3.up * 1.6f;
        const float lama = 0.7f;
        for (float t = 0f; t < lama; t += Time.deltaTime)
        {
            float u = t / lama;
            float e = u * u * (3f - 2f * u);
            Vector3 a = Vector3.Lerp(mulai, tengah, e);
            Vector3 b = Vector3.Lerp(tengah, tujuan, e);
            transform.position = Vector3.Lerp(a, b, e);
            float s = Mathf.Lerp(0.8f, 0.32f, e);
            float lebar = Mathf.Abs(Mathf.Cos(e * Mathf.PI * 4f));
            transform.localScale = new Vector3(s * Mathf.Max(0.3f, lebar), s, 1f);
            yield return null;
        }

        if (!sudahDihitung)
        {
            sudahDihitung = true;
            if (manager != null) manager.TambahKoin(nilai);
            if (papan != null) papan.Terima(nilai);
        }
        Destroy(gameObject);
    }

    bool DiKlik()
    {
        Camera kamera = Camera.main;
        if (kamera == null || PanelHari.Terbuka || MenuJeda.Terbuka) return false;

        Vector2 layar;
#if ENABLE_INPUT_SYSTEM
        Mouse mouse = Mouse.current;
        Touchscreen sentuh = Touchscreen.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) layar = mouse.position.ReadValue();
        else if (sentuh != null && sentuh.primaryTouch.press.wasPressedThisFrame) layar = sentuh.primaryTouch.position.ReadValue();
        else return false;
#else
        if (!Input.GetMouseButtonDown(0)) return false;
        layar = Input.mousePosition;
#endif
        if (frameAmbil == Time.frameCount) return false;
        Vector2 dunia = kamera.ScreenToWorldPoint(layar);
        if (Vector2.Distance(dunia, transform.position) > RadiusKlik) return false;
        frameAmbil = Time.frameCount;
        return true;
    }
}
