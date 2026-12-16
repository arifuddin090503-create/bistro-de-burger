using System.Collections.Generic;
using UnityEngine;

// Pelanggan di depan meja:
// - ekspresi wajah mengikuti sisa waktu pesanan (sama dengan tabung),
// - karakter bergerak supaya terasa hidup (senang, kesal, marah, hore),
// - tiap pelanggan baru bisa berupa karakter yang berbeda (lihat Daftar Karakter).
public class EkspresiPelanggan : MonoBehaviour
{
    // Satu set gambar untuk satu karakter. Diisi otomatis oleh Tools > Buat Pelanggan.
    [System.Serializable]
    public class DataKarakter
    {
        public string nama;
        public Sprite leherTangan;
        public Sprite baju;
        public Sprite muka;
        public Sprite rambut;
        public Sprite senang;
        public Sprite kesal;
        public Sprite marah;
        public Vector2 titikKaki;
        public Vector2 titikLeher;
        [Tooltip("Untuk karakter dari satu gambar utuh: kepala tidak miring sendiri, " +
                 "supaya rambut yang terpotong di leher tidak terlihat patah")]
        public bool kepalaMenyatu;
    }

    [Header("Lapisan wajah yang gambarnya diganti")]
    public SpriteRenderer wajah;

    [Header("Gambar ekspresi (karakter yang sedang tampil)")]
    public Sprite senang;
    public Sprite kesal;
    public Sprite marah;

    [Header("Batas sisa waktu (1 = penuh, 0 = habis)")]
    [Range(0f, 1f)] public float batasKesal = 0.66f;
    [Range(0f, 1f)] public float batasMarah = 0.33f;

    [Tooltip("Biarkan tercentang supaya tiap ekspresi jatuh tepat di posisi wajahnya")]
    public bool sejajarkanOtomatis = true;

    [Header("Gerakan")]
    public bool gerakAktif = true;
    [Tooltip("1 = normal, 0.5 = lebih kalem, 2 = lebih heboh")]
    [Range(0f, 3f)] public float kekuatanGerak = 1f;
    [Tooltip("Lama gerakan hore saat burger benar (detik)")]
    public float lamaHore = 0.5f;
    [Tooltip("Tinggi lompatan hore")]
    public float tinggiLompat = 0.55f;
    [Tooltip("Wajah memerah saat marah")]
    public bool wajahMemerah = true;

    [Header("Titik tumpu (diisi otomatis oleh Tools > Buat Pelanggan)")]
    [Tooltip("Ujung bawah badan: titik tumpu lompatan")]
    public Vector2 titikKaki = new Vector2(0f, -3.4f);
    [Tooltip("Pangkal kepala: titik putar saat kepala miring")]
    public Vector2 titikLeher = new Vector2(0.16f, -0.36f);

    [Header("Karakter yang datang bergantian (diisi otomatis)")]
    public List<DataKarakter> daftarKarakter = new List<DataKarakter>();
    [Tooltip("Kosong = berurutan (karakter 1, 2, 3, lalu kembali ke 1). Centang = acak.")]
    public bool urutanAcak = false;

    Vector3 TitikKaki => titikKaki;
    Vector3 TitikLeher => titikLeher;

    BurgerManager manager;
    Transform gerak;   // seluruh badan
    Transform kepala;  // muka, ekspresi, rambut
    SpriteRenderer rLeherTangan, rBaju, rMuka, rRambut;
    Vector3 kepalaAwal;
    float bobotSenang = 1f, bobotKesal, bobotMarah;
    float waktuHore = -1f;
    int karakterSekarang = -1;
    bool kepalaMenyatu;

    void Start()
    {
        rLeherTangan = CariLapisan("Leher dan Tangan");
        rBaju = CariLapisan("Baju");
        rMuka = CariLapisan("Muka");
        rRambut = CariLapisan("Rambut");

        if (gerakAktif) SiapkanGerak();

        if (daftarKarakter.Count > 0)
            PakaiKarakter(urutanAcak ? Random.Range(0, daftarKarakter.Count) : 0);
    }

    SpriteRenderer CariLapisan(string nama)
    {
        Transform t = transform.Find(nama);
        return t != null ? t.GetComponent<SpriteRenderer>() : null;
    }

    // Mengelompokkan lapisan karakter saat Play: semuanya di bawah "Gerak",
    // dan bagian kepala di bawah "Kepala", supaya bisa digerakkan terpisah.
    void SiapkanGerak()
    {
        List<Transform> anak = new List<Transform>();
        foreach (Transform t in transform) anak.Add(t);

        gerak = new GameObject("Gerak").transform;
        gerak.SetParent(transform, false);

        kepala = new GameObject("Kepala").transform;
        kepala.SetParent(gerak, false);

        foreach (Transform t in anak)
        {
            if (t.GetComponent<TabungKesabaran>() != null) continue; // tabung tidak ikut bergoyang
            t.SetParent(BagianKepala(t) ? kepala : gerak, false);
        }

        TataUlang();
    }

    bool BagianKepala(Transform t)
    {
        return t.name == "Muka" || t.name == "Rambut" || t.name == "Ekspresi" ||
               (wajah != null && t == wajah.transform);
    }

    // Menaruh tiap lapisan di tempatnya menurut titik tumpu karakter yang sedang tampil.
    void TataUlang()
    {
        if (gerak == null) return;

        gerak.localPosition = TitikKaki;
        kepalaAwal = TitikLeher - TitikKaki;
        kepala.localPosition = kepalaAwal;

        foreach (Transform t in gerak)
        {
            if (t == kepala) continue;
            SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
            if (sr != null) t.localPosition = PosisiLapisan(sr.sprite) - TitikKaki;
        }
        foreach (Transform t in kepala)
        {
            SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
            if (sr != null) t.localPosition = PosisiLapisan(sr.sprite) - TitikLeher;
        }
    }

    // Dipanggil BurgerManager saat pelanggan lama sudah keluar layar:
    // pelanggan berikutnya memakai karakter selanjutnya (1, 2, 3, lalu kembali ke 1).
    public void GantiKarakter()
    {
        if (daftarKarakter.Count < 2) return;

        int baru;
        if (urutanAcak)
        {
            baru = Random.Range(0, daftarKarakter.Count - 1);
            if (baru >= karakterSekarang) baru++; // tidak mengulang karakter yang sama
        }
        else
        {
            baru = (karakterSekarang + 1) % daftarKarakter.Count;
        }
        PakaiKarakter(baru);
    }

    void PakaiKarakter(int indeks)
    {
        DataKarakter k = daftarKarakter[indeks];
        karakterSekarang = indeks;

        Pasang(rLeherTangan, k.leherTangan);
        Pasang(rBaju, k.baju);
        Pasang(rMuka, k.muka);
        Pasang(rRambut, k.rambut);

        senang = k.senang;
        kesal = k.kesal;
        marah = k.marah;
        titikKaki = k.titikKaki;
        titikLeher = k.titikLeher;
        kepalaMenyatu = k.kepalaMenyatu;

        if (wajah != null) wajah.sprite = senang;
        if (rMuka != null) rMuka.color = Color.white;
        bobotSenang = 1f; bobotKesal = 0f; bobotMarah = 0f;

        TataUlang();
        Catat("pelanggan #" + indeks + " " + k.nama +
              " | muka=" + Nama(k.muka) + " rambut=" + Nama(k.rambut) + " baju=" + Nama(k.baju) +
              " | senang=" + Nama(k.senang) + " kesal=" + Nama(k.kesal) + " marah=" + Nama(k.marah) +
              " | tampil: muka=" + Nama(rMuka != null ? rMuka.sprite : null) +
              " wajah=" + Nama(wajah != null ? wajah.sprite : null) +
              " | leher=" + titikLeher + " kaki=" + titikKaki + " menyatu=" + kepalaMenyatu +
              " | induk wajah=" + (wajah != null && wajah.transform.parent != null ? wajah.transform.parent.name : "-") +
              " posisi wajah=" + (wajah != null ? wajah.transform.localPosition.ToString("F3") : "-") +
              " posisi muka=" + (rMuka != null ? rMuka.transform.localPosition.ToString("F3") : "-") +
              " | jumlah karakter=" + daftarKarakter.Count);
    }

    static string Nama(Sprite s)
    {
        if (s == null) return "(kosong)";
        return s.name + "[" + s.texture.width + "x" + s.texture.height + " rect=" + s.rect + " pivot=" + s.pivot + "]";
    }

    // Catatan untuk mencari masalah: ditulis ke Desain/catatan_pelanggan.txt di folder project.
    static void Catat(string pesan)
    {
#if UNITY_EDITOR
        try
        {
            string folder = System.IO.Path.Combine(Application.dataPath, "..", "Desain");
            System.IO.Directory.CreateDirectory(folder);
            System.IO.File.AppendAllText(System.IO.Path.Combine(folder, "catatan_pelanggan.txt"),
                System.DateTime.Now.ToString("HH:mm:ss") + "  " + pesan + "\n");
        }
        catch { }
#endif
    }

    static void Pasang(SpriteRenderer r, Sprite s)
    {
        if (r == null) return;
        r.sprite = s;
        r.enabled = s != null;
    }

    void Update()
    {
        if (manager == null)
        {
            manager = FindAnyObjectByType<BurgerManager>();
            if (manager == null) return;
        }

        int keadaan = 0; // 0 senang, 1 kesal, 2 marah
        if (!manager.BurgerBaruSelesai)
        {
            float sisa = manager.SisaPesanan01;
            if (sisa <= batasMarah) keadaan = 2;
            else if (sisa <= batasKesal) keadaan = 1;
        }

        // Semua gambar diambil langsung dari data karakter yang sedang tampil, setiap frame,
        // supaya tidak mungkin tercampur dengan gambar karakter sebelumnya.
        if (karakterSekarang >= 0 && karakterSekarang < daftarKarakter.Count)
        {
            DataKarakter k = daftarKarakter[karakterSekarang];
            senang = k.senang; kesal = k.kesal; marah = k.marah;
            titikKaki = k.titikKaki; titikLeher = k.titikLeher; kepalaMenyatu = k.kepalaMenyatu;
            if (rLeherTangan != null && rLeherTangan.sprite != k.leherTangan) Pasang(rLeherTangan, k.leherTangan);
            if (rBaju != null && rBaju.sprite != k.baju) Pasang(rBaju, k.baju);
            if (rMuka != null && rMuka.sprite != k.muka) Pasang(rMuka, k.muka);
            if (rRambut != null && rRambut.sprite != k.rambut) Pasang(rRambut, k.rambut);
        }

        Sprite tujuan = keadaan == 2 ? marah : (keadaan == 1 ? kesal : senang);
        if (tujuan == null) tujuan = senang; // karakter yang ekspresinya belum lengkap
        if (wajah != null && tujuan != null && wajah.sprite != tujuan)
        {
            wajah.sprite = tujuan;
            Catat("ekspresi -> " + tujuan.name);
            if (gerak == null && sejajarkanOtomatis) wajah.transform.localPosition = PosisiLapisan(tujuan);
        }

        if (gerak != null)
        {
            TataUlang(); // posisi tiap lapisan dihitung ulang setiap frame
            Gerakkan(keadaan);
        }
    }

    void Gerakkan(int keadaan)
    {
        float dt = Time.deltaTime;
        float laju = 6f * dt;
        bobotSenang = Mathf.MoveTowards(bobotSenang, keadaan == 0 ? 1f : 0f, laju);
        bobotKesal = Mathf.MoveTowards(bobotKesal, keadaan == 1 ? 1f : 0f, laju);
        bobotMarah = Mathf.MoveTowards(bobotMarah, keadaan == 2 ? 1f : 0f, laju);

        float t = Time.time;
        float k = kekuatanGerak;
        Vector3 pos = TitikKaki;
        Vector3 skala = Vector3.one;
        float miring = 0f;

        // Napas pelan, selalu ada.
        float napas = Mathf.Sin(t * 2.2f) * 0.012f * k;
        skala.y += napas;
        skala.x -= napas;

        // Senang: memantul riang, kepala miring kiri-kanan.
        pos.y += bobotSenang * Mathf.Abs(Mathf.Sin(t * 4.5f)) * 0.10f * k;
        miring += bobotSenang * Mathf.Sin(t * 2.25f) * 5f * k;

        // Kesal: kepala miring ke satu sisi, badan goyang, sesekali menghentak tak sabar.
        miring += bobotKesal * (-7f + Mathf.Sin(t * 3f) * 2.5f) * k;
        pos.x += bobotKesal * Mathf.Sin(t * 2f) * 0.05f * k;
        pos.y += bobotKesal * Mathf.Max(0f, Mathf.Sin(t * 9f)) * 0.035f * k;

        // Marah: bergetar, kepala menggeleng cepat, badan sedikit membesar.
        pos.x += bobotMarah * Mathf.Sin(t * 45f) * 0.03f * k;
        miring += bobotMarah * Mathf.Sin(t * 22f) * 3.5f * k;
        skala *= 1f + bobotMarah * 0.04f * k;

        // Hore: dua lompatan dengan badan memanjang lalu memendek.
        if (waktuHore >= 0f)
        {
            waktuHore += dt;
            float p = Mathf.Clamp01(waktuHore / Mathf.Max(0.05f, lamaHore));
            float lompat = Mathf.Abs(Mathf.Sin(p * Mathf.PI * 2f));
            pos.y += lompat * tinggiLompat;
            skala.y *= 1f + (lompat - 0.35f) * 0.14f;
            skala.x *= 1f - (lompat - 0.35f) * 0.10f;
            miring += Mathf.Sin(p * Mathf.PI * 4f) * 9f;
            if (p >= 1f) waktuHore = -1f;
        }

        gerak.localPosition = pos;
        gerak.localScale = skala;
        kepala.localPosition = kepalaAwal;
        if (kepalaMenyatu)
        {
            // Kepala dan badan satu kesatuan: seluruh badan condong sedikit, kepala tidak diputar sendiri.
            gerak.localRotation = Quaternion.Euler(0f, 0f, miring * 0.35f);
            kepala.localRotation = Quaternion.identity;
        }
        else
        {
            gerak.localRotation = Quaternion.identity;
            kepala.localRotation = Quaternion.Euler(0f, 0f, miring);
        }

        if (rMuka != null)
        {
            Color merah = new Color(1f, 0.74f, 0.70f, 1f);
            float kadar = wajahMemerah ? bobotMarah * (0.65f + 0.35f * Mathf.Sin(t * 8f)) : 0f;
            rMuka.color = Color.Lerp(Color.white, merah, kadar);
        }
    }

    // Dipanggil BurgerManager saat burger benar. Mengembalikan lama gerakannya (detik).
    public float Hore()
    {
        if (!gerakAktif || gerak == null) return 0f;
        waktuHore = 0f;
        return lamaHore;
    }

    // Semua lapisan karakter digambar di kanvas berukuran sama. Fungsi ini menghitung
    // posisi sebuah lapisan supaya jatuh di tempat yang sama seperti di gambar aslinya,
    // walaupun Unity memotong bagian kosong di sekeliling gambarnya.
    public static Vector3 PosisiLapisan(Sprite s)
    {
        if (s == null || s.texture == null) return Vector3.zero;
        float x = s.rect.x + s.pivot.x - s.texture.width / 2f;
        float y = s.rect.y + s.pivot.y - s.texture.height / 2f;
        return new Vector3(x, y, 0f) / s.pixelsPerUnit;
    }
}
