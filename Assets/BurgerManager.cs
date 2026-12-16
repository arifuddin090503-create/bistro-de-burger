using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Pengatur game burger ala Top Burger. TIDAK perlu dipasang ke objek apa pun:
// script ini membuat dirinya sendiri saat Play.
// - Semua objek yang namanya diawali "ASET_" otomatis jadi item nampan yang bisa diklik.
// - Pesanan acak muncul di pojok kanan atas: roti bawah, isian acak, roti atas.
// - Klik item sesuai urutan pesanan (dari bawah ke atas). Salah klik = item berkedip merah.
// - Burger lengkap = dapat koin, lalu pesanan baru muncul.
public class BurgerManager : MonoBehaviour
{
    // Tiap item punya KETEBALAN sendiri. Tumpukan = penjumlahan ketebalan semua item di bawahnya,
    // jadi pola pesanan apa pun (termasuk bahan dobel) tersusun benar tanpa disetel per kombinasi.
    [System.Serializable]
    public class ItemSetting
    {
        public string nama;
        [Tooltip("Ketebalan item ini, dalam pecahan dari tinggi gambarnya (0.22 = 22%). Makin besar, item di atasnya makin naik.")]
        public float tebal;
        [Tooltip("Geser item ini sendiri ke atas (+) atau ke bawah (-)")]
        public float geserY;
        [Tooltip("Ukuran item ini di burger. 1 = normal, 0.8 = lebih kecil, 1.2 = lebih besar. Berlaku mulai item yang dipasang berikutnya.")]
        public float ukuran = 1f;
    }

    [Header("Nama item")]
    [SerializeField] private string slotPrefix = "ASET_";
    [SerializeField] private string bottomBunName = "ASET_ROTI_BAWAH";
    [SerializeField] private string topBunName = "ASET_ROTI_ATAS";

    [Header("Pesanan")]
    [SerializeField] private int minFillings = 1;
    [SerializeField] private int maxFillings = 4;
    [SerializeField] private int coinsPerBurger = 10;
    [Tooltip("Matikan supaya satu pesanan tidak punya bahan yang sama dua kali")]
    [SerializeField] private bool izinkanDobel = false;

    [Header("Burger di meja")]
    [Tooltip("Lebar semua item di meja (satuan Unity). Semua aset sama lebar, jadi cukup satu angka.")]
    [SerializeField] private float lebarBurger = 2.7f;
    [Header("Nilai awal ketebalan (pecahan dari tinggi gambar)")]
    [SerializeField] private float tebalRotiBawah = 0.45f;
    [SerializeField] private float tebalIsian = 0.22f;
    [SerializeField] private float tebalRotiAtas = 0.55f;

    [Header("Atur tumpukan per item (bisa diubah langsung saat Play)")]
    [Tooltip("Centang supaya burger yang sudah jadi tidak langsung hilang (enak untuk mengatur tumpukan)")]
    [SerializeField] private bool tahanBurgerSelesai = false;
    [SerializeField] private List<ItemSetting> itemSettings = new List<ItemSetting>();

    [Header("Pesanan di pojok kanan atas")]
    [SerializeField] private Vector2 orderViewport = new Vector2(0.825f, 0.46f);
    [SerializeField] private float orderSize = 1.0f;
    [SerializeField] private float orderStep = 0.6f;

    [Header("Animasi")]
    [SerializeField] private float popDuration = 0.25f;
    [SerializeField] private float popOvershoot = 1.15f;
    [SerializeField] private float pressDuration = 0.15f;
    [SerializeField] private float pressScale = 0.85f;

    [Header("Sajikan: nampan dan pelanggan bergeser")]
    [Tooltip("Awalan nama objek nampan di scene")]
    [SerializeField] private string namaNampan = "Nampan_Saji";
    [SerializeField] private string namaPelanggan = "Pelanggan";
    [Tooltip("Lama burger yang sudah jadi terlihat sebelum dibawa pergi (detik)")]
    [SerializeField] private float jedaSebelumPergi = 0.6f;
    [Tooltip("Lama gerakan keluar atau masuk (detik)")]
    [SerializeField] private float durasiGeser = 0.45f;
    [Tooltip("Jeda antara nampan pergi dan pelanggan mulai pergi (detik)")]
    [SerializeField] private float jedaNampanKePelanggan = 0.15f;

    private Transform nampan, pelanggan;
    private Vector3 nampanAwal, pelangganAwal;
    private float geserBurgerX;
    private bool geserSiap;

    private readonly Dictionary<GameObject, Vector3> slotScales = new Dictionary<GameObject, Vector3>();
    private readonly List<GameObject> fillings = new List<GameObject>();
    private GameObject bottomSlot, topSlot;

    private readonly List<GameObject> order = new List<GameObject>();
    private readonly List<GameObject> orderIcons = new List<GameObject>();
    private readonly List<GameObject> burger = new List<GameObject>();

    private Vector3 spawnPos;
    private Transform papan;
    private Vector3 papanScale;
    private readonly List<string> burgerNames = new List<string>();
    private readonly List<float> burgerHeights = new List<float>();
    private Camera cam;
    private bool busy;
    private int coins;
    private string message = "";

    [Header("Koin jatuh di meja")]
    [Tooltip("Tempat koin mendarat di meja (satuan Unity)")]
    [SerializeField] private Vector2 posisiKoinMeja = new Vector2(2.75f, -1.0f);
    private PapanKoin papanKoin;

    [Header("Pesanan pendamping (kentang, kola, stroberi)")]
    [Tooltip("Awalan nama objek pendamping di scene. Pendamping tidak ditumpuk di burger, tapi diletakkan langsung di nampan.")]
    [SerializeField] private string sampingPrefix = "SAMPING_";
    [Tooltip("Kemungkinan sebuah pesanan memakai pendamping (0 sampai 1). Diatur per level oleh HasilLevel.")]
    [SerializeField, Range(0f, 1f)] private float peluangSamping = 0f;
    [Tooltip("Letak pendamping di nampan, dihitung dari tumpukan burger")]
    [SerializeField] private Vector2 geserSamping = new Vector2(2.1f, 0.35f);
    [Tooltip("Letak pendamping di kertas pesanan (kolom kanan, di seberang garis pembatas), dihitung dari kolom bahan burger")]
    [SerializeField] private Vector2 posisiSampingPesanan = new Vector2(1.5f, 1.0f);
    [SerializeField] private float ukuranSampingPesanan = 0.9f;
    private readonly List<GameObject> sideSlots = new List<GameObject>();
    private PengaturanPendamping aturSamping;
    [Tooltip("Jarak antara pendamping pertama dan kedua di nampan")]
    [SerializeField] private float jarakSamping = 1.8f;
    [Header("Kertas alas burger")]
    [Tooltip("Lebar kertas alas dibanding lebar roti. 1,35 = kertas menyembul sedikit di kiri dan kanan.")]
    [SerializeField] private float pengaliKertas = 1.35f;
    [Tooltip("Pendamping digeser sejauh ini ke kanan supaya tidak menimpa kertas")]
    [SerializeField] private float geserKarenaKertas = 0.55f;

    private static bool AdalahCamilan(GameObject slot)
    {
        string nama = slot.name.ToUpperInvariant();
        return nama.Contains("KENTANG") || nama.Contains("SOSIS");
    }

    private bool IsSamping(string nama)
    {
        return !string.IsNullOrEmpty(sampingPrefix) && nama.StartsWith(sampingPrefix, System.StringComparison.OrdinalIgnoreCase);
    }

    // Diatur per level oleh HasilLevel.
    public void AturSamping(float peluang)
    {
        peluangSamping = Mathf.Clamp01(peluang);
    }

    // Dibaca script lain (misalnya ekspresi pelanggan).
    // LamaPesanan = berapa detik pesanan yang sekarang sudah menunggu.
    public float LamaPesanan { get; private set; }
    // true selama burger baru saja selesai dan pesanan berikutnya belum muncul.
    public bool BurgerBaruSelesai => busy && !gagal;

    // Batas waktu tiap pesanan (detik). 0 = tanpa batas waktu.
    public float BatasWaktuPesanan { get; set; } = 20f;
    // Sisa waktu pesanan sebagai pecahan: 1 = baru muncul, 0 = waktu habis.
    public float SisaPesanan01 =>
        BatasWaktuPesanan <= 0f ? 1f : Mathf.Clamp01(1f - LamaPesanan / BatasWaktuPesanan);
    // Jumlah pesanan yang gagal karena waktunya habis.
    public int PesananGagal { get; private set; }
    private bool gagal;

    // Jumlah koin yang dikumpulkan di level ini.
    public int Koin => coins;
    public void TambahKoin(int jumlah) { coins += jumlah; }
    [System.NonSerialized] public int pengaliKoin = 1;   // 2 kalau bantuan Koin Ganda dibeli

    // Dipanggil saat layar hasil muncul: pesanan dan papannya disembunyikan.
    public void SembunyikanPesanan()
    {
        foreach (GameObject icon in orderIcons) if (icon != null) icon.SetActive(false);
        if (papan == null)
        {
            GameObject found = GameObject.Find("Kertas_Pesanan");
            if (found != null) papan = found.transform;
        }
        if (papan != null) papan.gameObject.SetActive(false);
    }
    // true setelah level berakhir (menang atau kalah): klik bahan dan hitungan waktu pesanan berhenti.
    public bool Selesai { get; private set; }

    // Target tercapai tapi koin terakhir masih boleh diambil: tidak ada pesanan atau klik bahan baru.
    public bool Menutup { get; private set; }
    public void Pesan(string teks) { message = teks; }
    public void MulaiPenutupan() { Menutup = true; message = ""; }

    public void AkhiriPermainan()
    {
        Selesai = true;
        message = "";
    }

    // ---- Menu yang terkunci ----
    // Bahan dan pendamping yang baru terbuka di level lebih tinggi tampil gelap bertanda gembok,
    // tidak bisa dipakai, dan tidak muncul di pesanan. Jadwalnya ada di DataLevel.LevelBukaMenu.
    private readonly HashSet<GameObject> terkunci = new HashSet<GameObject>();
    private readonly Dictionary<GameObject, Color> warnaAsli = new Dictionary<GameObject, Color>();
    private readonly List<GameObject> gembok = new List<GameObject>();

    private int levelMenu;   // 0 = belum diatur

    public void AturMenu(int level)
    {
        levelMenu = level;
        // HasilLevel bisa berjalan sebelum Start di sini selesai (daftar bahan masih kosong).
        // Kalau begitu levelnya diingat dan dipasang di akhir Start.
        if (slotScales.Count == 0) return;

        terkunci.Clear();
        foreach (GameObject g in gembok) if (g != null) Destroy(g);
        gembok.Clear();
        Sprite gambarGembok = Resources.Load<Sprite>("PanelHari/Gembok");

        foreach (GameObject slot in slotScales.Keys)
        {
            if (slot == bottomSlot || slot == topSlot) continue;
            SpriteRenderer sr = slot.GetComponent<SpriteRenderer>();
            if (sr == null) continue;
            if (!warnaAsli.ContainsKey(slot)) warnaAsli[slot] = sr.color;

            bool kunci = DataLevel.LevelBukaMenu(slot.name) > level;
            sr.color = kunci ? new Color(0.32f, 0.32f, 0.32f, warnaAsli[slot].a) : warnaAsli[slot];
            if (!kunci) continue;

            terkunci.Add(slot);
            if (gambarGembok == null) continue;
            GameObject ikon = new GameObject("Gembok_" + slot.name);
            ikon.transform.position = sr.bounds.center;
            float lebar = gambarGembok.bounds.size.x;
            ikon.transform.localScale = Vector3.one * (0.75f / Mathf.Max(0.01f, lebar));
            SpriteRenderer gr = ikon.AddComponent<SpriteRenderer>();
            gr.sprite = gambarGembok;
            gr.sortingLayerID = sr.sortingLayerID;
            gr.sortingOrder = sr.sortingOrder + 5;
            gembok.Add(ikon);
        }

        // Pesanan pertama yang sudah muncul (dan belum disentuh) dibuat ulang dengan menu yang baru.
        if (!Selesai && order.Count > 0 && burger.Count == 0 && !busy) NewOrder();

        StartCoroutine(KedipMenuBaru(level));
    }

    // Menu yang baru terbuka hari ini berdenyut tiga kali begitu level mulai, supaya pemain menyadarinya.
    private IEnumerator KedipMenuBaru(int level)
    {
        List<GameObject> baru = new List<GameObject>();
        List<string> namaBaru = new List<string>();
        foreach (string nama in DataLevel.MenuBaru(level))
        {
            foreach (GameObject slot in slotScales.Keys)
                if (string.Equals(slot.name, nama, System.StringComparison.OrdinalIgnoreCase))
                {
                    baru.Add(slot);
                    namaBaru.Add(DataLevel.NamaMenu(nama));
                }
        }
        if (baru.Count == 0) yield break;

        while (PanelHari.Terbuka) yield return null;
        yield return new WaitForSeconds(0.4f);

        string pesan = "Menu baru: " + string.Join(" dan ", namaBaru) + "!";
        message = pesan;
        for (int k = 0; k < 3; k++)
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float s = 1f + 0.3f * Mathf.Sin(t / 0.6f * Mathf.PI);
                foreach (GameObject g in baru) if (g != null) g.transform.localScale = slotScales[g] * s;
                yield return null;
            }
        foreach (GameObject g in baru) if (g != null) g.transform.localScale = slotScales[g];
        if (message == pesan) message = "";
    }

    // Jumlah bahan isian per pesanan (di luar dua roti). Diatur per level oleh HasilLevel.
    public void AturPesanan(int minIsian, int maxIsian)
    {
        minFillings = Mathf.Max(1, minIsian);
        maxFillings = Mathf.Max(minFillings, maxIsian);

        // Pesanan pertama yang sudah muncul (dan belum disentuh) dibuat ulang dengan aturan baru.
        if (!Selesai && order.Count > 0 && burger.Count == 0 && !busy) NewOrder();
    }

    private static bool sudahDaftar;

    // Membuat BurgerManager otomatis. [RuntimeInitializeOnLoadMethod] hanya berjalan sekali saat game
    // mulai, jadi scene yang dimuat ulang (Ulangi, Lanjut, kembali dari layar Pilih Level) tidak akan
    // mendapat BurgerManager lagi dan pesanan tidak muncul. Karena itu kita juga mendengarkan setiap
    // scene yang selesai dimuat.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (!sudahDaftar)
        {
            sudahDaftar = true;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) => PastikanAda();
        }
        PastikanAda();
    }

    private static void PastikanAda()
    {
        if (FindAnyObjectByType<BurgerManager>() != null) return;
        // Hanya di scene permainan (ada roti bawah), bukan di layar menu.
        if (GameObject.Find("ASET_ROTI_BAWAH") == null) return;
        new GameObject("BurgerManager").AddComponent<BurgerManager>();
    }

    private void OnDestroy()
    {
        Suara.HentikanMusik();   // keluar dari level: musik berhenti
    }

    private void Start()
    {
        Suara.MulaiMusik();
        cam = Camera.main;
        // Strip atas baru (koin, waktu, bendera). Kalau gambarnya tidak ada, pakai papan koin lama.
        HudAtas hud = HudAtas.Pasang();
        papanKoin = hud != null ? hud.Koin : PapanKoin.Pasang();
        aturSamping = FindAnyObjectByType<PengaturanPendamping>();

        GameObject sp = GameObject.Find("SpawnPoint");
        spawnPos = sp != null ? sp.transform.position : transform.position;

        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            GameObject go = sr.gameObject;

            // Pendamping: bisa diklik seperti bahan lain, tapi tidak masuk daftar bahan burger.
            if (IsSamping(go.name))
            {
                if (go.GetComponent<Collider2D>() == null) go.AddComponent<BoxCollider2D>();
                slotScales[go] = go.transform.localScale;
                sideSlots.Add(go);
                continue;
            }

            if (!go.name.StartsWith(slotPrefix, System.StringComparison.OrdinalIgnoreCase)) continue;
            if (go.GetComponent<Collider2D>() == null) go.AddComponent<BoxCollider2D>();
            slotScales[go] = go.transform.localScale;

            if (string.Equals(go.name, bottomBunName, System.StringComparison.OrdinalIgnoreCase)) bottomSlot = go;
            else if (string.Equals(go.name, topBunName, System.StringComparison.OrdinalIgnoreCase)) topSlot = go;
            else fillings.Add(go);
        }

        if (bottomSlot == null || topSlot == null)
        {
            Debug.LogWarning($"BurgerManager: objek {bottomBunName} atau {topBunName} tidak ditemukan.");
            enabled = false;
            return;
        }

        PasangKertasBurger();

        // Matikan script roti lama supaya roti tidak muncul dobel,
        // dan pakai lebar prefab rotinya sebagai lebar burger (kalau ada).
        foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (mb.GetType().Name != "BottomBunSpawner") continue;
            FieldInfo field = mb.GetType().GetField("bunPrefab", BindingFlags.NonPublic | BindingFlags.Instance);
            GameObject prefab = field != null ? field.GetValue(mb) as GameObject : null;
            if (prefab != null)
            {
                SpriteRenderer pr = prefab.GetComponent<SpriteRenderer>();
                if (pr != null && pr.sprite != null)
                    lebarBurger = pr.sprite.bounds.size.x * prefab.transform.localScale.x;
            }
            mb.enabled = false;
        }

        // Ambil pengaturan yang tersimpan dari Play sebelumnya.
        LoadSettings();

        // Isi daftar pengaturan per item (yang sudah ada tidak diubah).
        foreach (GameObject slot in slotScales.Keys)
        {
            if (GetSetting(slot.name) == null)
            {
                float pecahan = slot == bottomSlot ? tebalRotiBawah : (slot == topSlot ? tebalRotiAtas : tebalIsian);
                itemSettings.Add(new ItemSetting { nama = slot.name, tebal = pecahan, geserY = 0f, ukuran = IsSamping(slot.name) ? 0.38f : 1f });
            }
        }

        if (levelMenu > 0) AturMenu(levelMenu);   // menu terkunci yang sudah diminta HasilLevel

        NewOrder();
    }

    private void Update()
    {
        if (Selesai || Menutup || PanelHari.Terbuka || MenuJeda.Terbuka) return;   // panel sebelum main atau menu jeda masih tampil

        if (!busy)
        {
            LamaPesanan += Time.deltaTime;
            if (BatasWaktuPesanan > 0f && LamaPesanan >= BatasWaktuPesanan)
            {
                StartCoroutine(GagalPesanan());
                return;
            }
        }

        if (!ClickedThisFrame(out Vector2 screenPos)) return;

        Vector2 worldPos = cam.ScreenToWorldPoint(screenPos);

        // Gambar item punya bagian transparan, jadi collider-nya bisa saling tumpuk.
        // Pilih item yang tengahnya paling dekat dengan titik klik.
        GameObject clicked = null;
        float bestDistance = float.MaxValue;
        foreach (Collider2D hit in Physics2D.OverlapPointAll(worldPos))
        {
            if (!slotScales.ContainsKey(hit.gameObject)) continue;
            float d = Vector2.Distance(worldPos, hit.bounds.center);
            if (d < bestDistance)
            {
                bestDistance = d;
                clicked = hit.gameObject;
            }
        }
        if (clicked == null) return;

        // Menu yang belum terbuka: tidak dihitung salah, hanya berkedip dan memberi tahu kapan terbuka.
        if (terkunci.Contains(clicked))
        {
            StartCoroutine(FlashRed(clicked));
            Suara.Ketuk();
            message = "Menu ini terbuka di Hari " + DataLevel.LevelBukaMenu(clicked.name);
            return;
        }

        StartCoroutine(PressSlot(clicked.transform, slotScales[clicked]));
        HandleClick(clicked);
    }

    private void HandleClick(GameObject slot)
    {
        if (busy) return;

        // Pendamping (kentang, minuman) boleh diambil kapan saja, sebelum, di tengah, atau sesudah burger.
        // Caranya: pendamping yang diklik dimajukan ke urutan sekarang; urutan bahan burger tidak berubah.
        int berikut = burger.Count;
        if (IsSamping(slot.name))
        {
            int j = order.IndexOf(slot, berikut);
            if (j > berikut)
            {
                order.RemoveAt(j);
                order.Insert(berikut, slot);
                GameObject ikon = orderIcons[j];
                orderIcons.RemoveAt(j);
                orderIcons.Insert(berikut, ikon);
            }
        }

        GameObject expected = order[burger.Count];
        if (slot != expected)
        {
            Suara.Salah();
            StartCoroutine(GetarKamera(0.07f, 0.25f));
            message = "Salah! Yang benar: " + Pretty(expected);
            if (burger.Count < orderIcons.Count && orderIcons[burger.Count] != null)
                TaruhTanda(false, TengahPesanan(), 1.5f, 0.7f);
            StartCoroutine(FlashRed(slot));
            return;
        }

        AddPiece(slot);
        if (burger.Count < order.Count) Suara.Pop(burger.Count - 1);   // bahan terakhir diganti bunyi burger jadi
        SetAlpha(orderIcons[burger.Count - 1], 0.35f); // tandai pesanan yang sudah dibuat
        message = "";

        if (burger.Count == order.Count)
            StartCoroutine(CompleteBurger());
    }

    private void NewOrder()
    {
        LamaPesanan = 0f;
        foreach (GameObject icon in orderIcons) Destroy(icon);
        orderIcons.Clear();
        foreach (GameObject tanda in tandaPesanan) if (tanda != null) Destroy(tanda);
        tandaPesanan.Clear();
        order.Clear();

        order.Add(bottomSlot);
        // Hanya bahan yang menunya sudah terbuka di level ini (lihat AturMenu).
        List<GameObject> pool = fillings.FindAll(f => !terkunci.Contains(f));
        if (pool.Count == 0) pool = new List<GameObject>(fillings);
        int count = Random.Range(minFillings, maxFillings + 1);

        // Dobel: satu bahan pipih (daging, keju, dst) bertumpuk dua. Dobel memakai jatah dua lapisan dari jumlah isian,
        // jadi pesanan tidak lebih panjang dan papan pesanan tetap muat. Paling banyak satu dobel per pesanan.
        GameObject dobel = null;
        if (count >= 3 && Random.value < DataLevel.PeluangDobel(levelMenu))
        {
            List<GameObject> calon = pool.FindAll(f => DataLevel.BisaDobel(f.name));
            if (calon.Count > 0) dobel = calon[Random.Range(0, calon.Count)];
        }

        List<GameObject> isi = new List<GameObject>();
        if (dobel != null) pool.Remove(dobel);
        int biasa = Mathf.Min(dobel != null ? count - 2 : count, pool.Count);   // tiap bahan biasa maksimal sekali
        for (int i = 0; i < biasa; i++)
        {
            int pick = Random.Range(0, pool.Count);
            isi.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
        if (dobel != null)
        {
            int tempat = Random.Range(0, isi.Count + 1);
            isi.Insert(tempat, dobel);
            isi.Insert(tempat, dobel);   // dua lapisan berdampingan
        }
        order.AddRange(isi);
        order.Add(topSlot);

        // Kadang ada pendamping setelah burger: satu saja, atau satu camilan (kentang, sosis) dengan satu minuman atau es krim.
        int jumlahLapisan = order.Count;
        List<GameObject> sampingTersedia = sideSlots.FindAll(s => !terkunci.Contains(s));
        if (sampingTersedia.Count > 0 && Random.value < peluangSamping)
        {
            GameObject pertama = sampingTersedia[Random.Range(0, sampingTersedia.Count)];
            order.Add(pertama);

            if (Random.value < peluangSamping * 0.7f)
            {
                // Pasangannya harus beda jenis: camilan dengan minuman atau es krim.
                List<GameObject> pasangan = sampingTersedia.FindAll(s => AdalahCamilan(s) != AdalahCamilan(pertama));
                if (pasangan.Count > 0)
                {
                    GameObject kedua = pasangan[Random.Range(0, pasangan.Count)];
                    if (AdalahCamilan(kedua)) order.Insert(jumlahLapisan, kedua);
                    else order.Add(kedua);
                }
            }
        }
        int jumlahSamping = order.Count - jumlahLapisan;

        Vector3 basePos = cam.ViewportToWorldPoint(new Vector3(orderViewport.x, orderViewport.y, 0f));
        basePos.z = 0f;
        // Daftar yang lebih panjang dirapatkan supaya tidak menabrak strip atas.
        float langkah = Mathf.Min(orderStep, 3.1f / Mathf.Max(1, jumlahLapisan - 1));
        for (int i = 0; i < order.Count; i++)
        {
            GameObject icon;
            if (IsSamping(order[i].name))
            {
                // Pendamping ada di kolom kanan kertas pesanan, di seberang garis pembatas.
                Vector3 posisiIkon = basePos + (Vector3)posisiSampingPesanan;
                float ukuranIkon = ukuranSampingPesanan;
                if (aturSamping != null)
                {
                    if (aturSamping.titikPesanan != null)
                    {
                        posisiIkon = aturSamping.titikPesanan.position;
                        posisiIkon.z = 0f;
                    }
                    ukuranIkon = aturSamping.ukuranDiPesanan;
                }
                // Dua pendamping disusun atas dan bawah di kolom yang sama.
                if (jumlahSamping > 1) posisiIkon.y += i == jumlahLapisan ? 0.65f : -0.65f;
                icon = CopySprite(order[i], "Pesanan_" + i, posisiIkon,
                    slotScales[order[i]] * orderSize * ukuranIkon, 100 + i);
            }
            else
            {
                icon = CopySprite(order[i], "Pesanan_" + i,
                    basePos + Vector3.up * (langkah * i),
                    IkonScale(order[i]), 100 + i);
            }
            orderIcons.Add(icon);
            StartCoroutine(PopInTunda(icon.transform, 0.15f + 0.1f * i));
        }

        // Papan pesanan muncul dengan animasi pop tiap ada pesanan baru.
        if (papan == null)
        {
            GameObject found = GameObject.Find("Kertas_Pesanan");
            if (found != null) { papan = found.transform; papanScale = papan.localScale; }
        }
        if (papan != null)
        {
            papan.localScale = papanScale;
            // Saat panel sebelum main terbuka waktu berhenti, jadi animasi pop akan macet di ukuran kebesaran.
            if (!PanelHari.Terbuka) StartCoroutine(PopIn(papan));
        }
    }

    // Bahan di papan pesanan muncul satu per satu (pop), mulai dari bawah.
    private IEnumerator PopInTunda(Transform target, float tunda)
    {
        Vector3 akhir = target.localScale;
        target.localScale = Vector3.zero;
        yield return new WaitForSeconds(tunda);
        if (target == null) yield break;
        target.localScale = akhir;
        yield return PopIn(target);
    }

    // ---------- Getar layar (salah klik, pesanan gagal) ----------
    private int tokenGetar;
    private bool kameraTersimpan;
    private Vector3 posisiKameraAsal;

    private IEnumerator GetarKamera(float kuat, float lama)
    {
        if (cam == null) yield break;
        Transform c = cam.transform;
        if (!kameraTersimpan) { posisiKameraAsal = c.position; kameraTersimpan = true; }
        int token = ++tokenGetar;
        for (float t = 0f; t < lama; t += Time.deltaTime)
        {
            if (token != tokenGetar) yield break;   // getaran yang lebih baru mengambil alih
            float k = 1f - t / lama;
            Vector2 acak = Random.insideUnitCircle * kuat * k;
            c.position = posisiKameraAsal + new Vector3(acak.x, acak.y, 0f);
            yield return null;
        }
        if (token == tokenGetar) c.position = posisiKameraAsal;
    }

    // ---------- Bahan jatuh ke burger lalu memantul kecil ----------
    private readonly Dictionary<GameObject, float> waktuJatuh = new Dictionary<GameObject, float>();

    private float LompatJatuh(GameObject g)
    {
        float mulai;
        if (g == null || !waktuJatuh.TryGetValue(g, out mulai)) return 0f;
        float t = Time.time - mulai;
        if (t > 0.6f) { waktuJatuh.Remove(g); return 0f; }
        return 0.35f * Mathf.Exp(-5f * t) * Mathf.Abs(Mathf.Cos(12f * t));
    }

    private void AddPiece(GameObject slot)
    {
        GameObject piece = CopySprite(slot, "Burger_" + Pretty(slot), spawnPos, PieceScale(slot), 50 + burger.Count);
        piece.GetComponent<SpriteRenderer>().sprite = SpriteBurger(slot);
        burger.Add(piece);
        burgerNames.Add(slot.name);
        burgerHeights.Add(TinggiLapisan(slot));
        if (slot == bottomSlot) TambahKertas(piece);
        waktuJatuh[piece] = Time.time;
        LayoutBurger();
        StartCoroutine(PopIn(piece.transform));
    }

    // Susun ulang tumpukan tiap frame, jadi perubahan angka di Inspector langsung terlihat.
    private void LateUpdate()
    {
        LayoutBurger();
        PerbaruiPanah();
    }

    private void LayoutBurger()
    {
        float tengahSebelumnya = 0f;
        float tebalSebelumnya = 0f;
        bool lapisanPertama = true;   // pendamping bisa diambil duluan, jadi roti bawah belum tentu di urutan 0
        for (int i = 0; i < burger.Count; i++)
        {
            if (burger[i] == null) continue;

            // Pendamping tidak ditumpuk: diletakkan langsung di nampan di samping burger.
            if (IsSamping(burgerNames[i]))
            {
                // Pendamping kedua diletakkan di sebelah kanan yang pertama.
                float geserKedua = 0f;
                for (int k = 0; k < i; k++) if (IsSamping(burgerNames[k])) geserKedua += jarakSamping;

                // Pendamping tegak, kecuali kolom Miring diisi di PengaturanPendamping.
                float miring = 0f, diatur;
                if (aturSamping != null && aturSamping.CariMiring(burgerNames[i], out diatur)) miring = diatur;
                burger[i].transform.rotation = Quaternion.Euler(0f, 0f, geserKedua > 0f ? miring : -miring);
                if (adaKertas) geserKedua += geserKarenaKertas;

                if (aturSamping != null && aturSamping.titikNampan != null)
                {
                    // Titik di Scene view = bagian bawah pendamping; pusat gambarnya setengah tingginya di atas titik itu.
                    float setengah = burger[i].GetComponent<SpriteRenderer>().sprite.bounds.size.y * burger[i].transform.localScale.y * 0.5f;
                    burger[i].transform.position = new Vector3(aturSamping.titikNampan.position.x + geserBurgerX + geserKedua, aturSamping.titikNampan.position.y + setengah, spawnPos.z);
                }
                else
                {
                    burger[i].transform.position = new Vector3(spawnPos.x + geserBurgerX + geserSamping.x + geserKedua, spawnPos.y + geserSamping.y, spawnPos.z);
                }
                burger[i].transform.position += Vector3.up * LompatJatuh(burger[i]);
                continue;
            }

            ItemSetting set = GetSetting(burgerNames[i]) ?? new ItemSetting();

            // Titik tengah item = titik tengah item di bawahnya + setengah tebal masing-masing.
            float tebalDunia = set.tebal * burgerHeights[i];
            float tengah = lapisanPertama ? spawnPos.y : tengahSebelumnya + tebalSebelumnya / 2f + tebalDunia / 2f;
            lapisanPertama = false;
            burger[i].transform.position = new Vector3(spawnPos.x + geserBurgerX, tengah + set.geserY + LompatJatuh(burger[i]), spawnPos.z);

            tengahSebelumnya = tengah;
            tebalSebelumnya = tebalDunia;
        }
    }

    // Simpan pengaturan tumpukan otomatis saat Play dihentikan.
    [System.Serializable]
    private class SettingsSave { public List<ItemSetting> items; }
    private const string SaveKey = "BurgerManager_ItemSettings_v4";
    private bool skipSave;

    private void OnDisable()
    {
        if (itemSettings.Count == 0 || skipSave) return;
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new SettingsSave { items = itemSettings }));
        PlayerPrefs.Save();
    }

    private void LoadSettings()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;
        SettingsSave saved = JsonUtility.FromJson<SettingsSave>(PlayerPrefs.GetString(SaveKey));
        if (saved == null || saved.items == null) return;
        foreach (ItemSetting item in saved.items)
        {
            ItemSetting existing = GetSetting(item.nama);
            if (existing != null)
            {
                existing.tebal = item.tebal;
                existing.geserY = item.geserY;
                existing.ukuran = item.ukuran;
            }
            else itemSettings.Add(item);
        }
    }

    // Titik tiga komponen di Inspector > "Reset Tumpukan": kembali ke nilai awal di Play berikutnya.
    [ContextMenu("Reset Tumpukan")]
    private void ResetStackSettings()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        skipSave = true;
        Debug.Log("BurgerManager: pengaturan tumpukan direset. Stop lalu Play lagi.");
    }

    private ItemSetting GetSetting(string itemName)
    {
        foreach (ItemSetting set in itemSettings)
            if (set.nama == itemName) return set;
        return null;
    }

    private Vector3 PieceScale(GameObject slot)
    {
        GambarDiBurger khusus = slot.GetComponent<GambarDiBurger>();
        float skala = lebarBurger / SpriteBurger(slot).bounds.size.x * (khusus != null ? khusus.pengaliUkuran : 1f);
        ItemSetting set = GetSetting(slot.name);
        if (set != null && set.ukuran > 0f) skala *= set.ukuran;

        // Ukuran pendamping diatur di PengaturanPendamping (Scene view), menggantikan angka di daftar item.
        float ukuranSamping;
        if (IsSamping(slot.name) && aturSamping != null && aturSamping.CariUkuran(slot.name, out ukuranSamping))
            skala = lebarBurger / SpriteBurger(slot).bounds.size.x * ukuranSamping;

        return new Vector3(skala, skala, 1f);
    }

    private IEnumerator CompleteBurger()
    {
        busy = true;
        burgerSelesaiTutorial++;
        Suara.Selesai();
        Suara.Sorak();
        // Koin baru dihitung setelah pemain mengambilnya dari meja (lihat KoinJatuh).
        message = "Burger benar! Ambil koinnya di meja";
        TaruhTanda(true, TengahPesanan(), 1.5f, 0f);
        // Satu koin jatuh ke meja; diklik pemain lalu terbang masuk ke papan koin.
        KoinJatuh.Muncul(posisiKoinMeja, coinsPerBurger * pengaliKoin, papanKoin, this);

        // Tambah angka target di bar bendera (0/20 menjadi 1/20, dan seterusnya).
        BarLevel barLevel = FindAnyObjectByType<BarLevel>();
        if (barLevel != null) barLevel.BurgerBenar();

        // Pelanggan bersorak "hore" dulu, baru pergi.
        float tunggu = jedaSebelumPergi;
        EkspresiPelanggan pelangganHore = FindAnyObjectByType<EkspresiPelanggan>();
        if (pelangganHore != null) tunggu = Mathf.Max(tunggu, pelangganHore.Hore() + 0.1f);
        yield return new WaitForSeconds(tunggu);
        while (tahanBurgerSelesai) yield return null; // tunggu sampai centangnya dilepas

        // Nampan berisi burger dan pelanggan bergeser keluar ke kiri (makanan diambil).
        yield return GeserKeluar();
        HapusBurger();
        message = "";
        if (Selesai || Menutup) yield break;   // level berakhir: tidak ada pesanan baru
        GantiPelanggan();
        NewOrder();
        // Nampan kosong dan pelanggan berikutnya masuk dari kanan.
        yield return GeserMasuk();
        busy = false;
    }

    // Waktu pesanan habis: pelanggan pergi, burger yang belum jadi dibuang,
    // tidak ada koin, lalu pesanan baru muncul.
    private IEnumerator GagalPesanan()
    {
        busy = true;
        gagal = true;
        PesananGagal++;
        Suara.Gagal();
        StartCoroutine(GetarKamera(0.1f, 0.35f));
        message = "Waktu habis! Pesanan gagal";
        TaruhTanda(false, TengahPesanan(), 1.5f, 0f);
        yield return new WaitForSeconds(1f);

        yield return GeserKeluar();
        HapusBurger();
        message = "";
        if (Selesai) { gagal = false; yield break; }   // level berakhir: tidak ada pesanan baru
        GantiPelanggan();
        NewOrder();
        gagal = false;
        yield return GeserMasuk();
        busy = false;
    }

    // Saat pelanggan lama sudah di luar layar, pelanggan berikutnya memakai karakter lain.
    private void GantiPelanggan()
    {
        EkspresiPelanggan p = FindAnyObjectByType<EkspresiPelanggan>();
        if (p != null) p.GantiKarakter();
    }

    private void HapusBurger()
    {
        foreach (GameObject piece in burger) Destroy(piece);
        burger.Clear();
        burgerNames.Clear();
        burgerHeights.Clear();
    }

    // Jarak geser = selebar layar lebih sedikit, supaya benar-benar hilang dari pandangan.
    private float JarakGeser()
    {
        return cam.orthographicSize * cam.aspect * 2f + 3f;
    }

    private void SiapkanGeser()
    {
        if (geserSiap) return;
        geserSiap = true;

        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sr.name.StartsWith(namaNampan, System.StringComparison.OrdinalIgnoreCase))
            {
                nampan = sr.transform;
                nampanAwal = nampan.position;
                break;
            }
        }

        GameObject p = GameObject.Find(namaPelanggan);
        if (p != null)
        {
            pelanggan = p.transform;
            pelangganAwal = pelanggan.position;
        }
    }

    private void GeserNampan(float x)
    {
        geserBurgerX = x;
        if (nampan != null) nampan.position = nampanAwal + Vector3.right * x;
    }

    private void GeserPelanggan(float x)
    {
        if (pelanggan != null) pelanggan.position = pelangganAwal + Vector3.right * x;
    }

    // Keluar bergantian: nampan berisi burger dulu, baru pelanggannya menyusul.
    private IEnumerator GeserKeluar()
    {
        SiapkanGeser();
        float jarak = JarakGeser();

        for (float t = 0f; t < durasiGeser; t += Time.deltaTime)
        {
            float k = t / durasiGeser;
            GeserNampan(-jarak * k * k); // makin lama makin cepat
            yield return null;
        }
        GeserNampan(-jarak);

        yield return new WaitForSeconds(jedaNampanKePelanggan);

        for (float t = 0f; t < durasiGeser; t += Time.deltaTime)
        {
            float k = t / durasiGeser;
            GeserPelanggan(-jarak * k * k);
            yield return null;
        }
        GeserPelanggan(-jarak);
    }

    // Masuk bersamaan: nampan kosong dan pelanggan berikutnya datang dari kanan.
    private IEnumerator GeserMasuk()
    {
        SiapkanGeser();
        float jarak = JarakGeser();
        for (float t = 0f; t < durasiGeser; t += Time.deltaTime)
        {
            float k = 1f - t / durasiGeser;
            GeserNampan(jarak * k * k); // melambat saat tiba
            GeserPelanggan(jarak * k * k);
            yield return null;
        }
        GeserNampan(0f);
        GeserPelanggan(0f);
    }

    private GameObject CopySprite(GameObject source, string name, Vector3 pos, Vector3 scale, int sortingOrder)
    {
        SpriteRenderer src = source.GetComponent<SpriteRenderer>();
        GameObject go = new GameObject(name);
        go.transform.position = pos;
        go.transform.localScale = scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteIkon(source);
        sr.sharedMaterial = src.sharedMaterial;
        sr.sortingLayerID = src.sortingLayerID;
        sr.sortingOrder = src.sortingOrder + sortingOrder;
        return go;
    }

    // Gambar bahan di dalam burger dan di kertas pesanan. Biasanya sama dengan gambar di nampan,
    // tapi bahan seperti saus tampil sebagai botol di nampan dan sebagai kelokan saus di burger.
    private static Sprite SpriteBurger(GameObject slot)
    {
        GambarDiBurger g = slot.GetComponent<GambarDiBurger>();
        if (g != null && g.gambar != null) return g.gambar;
        return slot.GetComponent<SpriteRenderer>().sprite;
    }

    // Gambar di kertas pesanan.
    private static Sprite SpriteIkon(GameObject slot)
    {
        GambarDiBurger g = slot.GetComponent<GambarDiBurger>();
        if (g != null && g.hanyaDiBurger) return slot.GetComponent<SpriteRenderer>().sprite;
        return SpriteBurger(slot);
    }

    // Tinggi lapisan untuk menghitung tumpukan (kertas alas tidak ikut dihitung).
    private float TinggiLapisan(GameObject slot)
    {
        GambarDiBurger g = slot.GetComponent<GambarDiBurger>();
        if (g != null && g.hanyaDiBurger)
        {
            Sprite asli = slot.GetComponent<SpriteRenderer>().sprite;
            ItemSetting set = GetSetting(slot.name);
            float ukuran = set != null && set.ukuran > 0f ? set.ukuran : 1f;
            return asli.bounds.size.y * lebarBurger / asli.bounds.size.x * ukuran;
        }
        return SpriteBurger(slot).bounds.size.y * PieceScale(slot).y;
    }

    // Kertas alas di bawah roti bawah (Assets/Resources/Burger/Roti_Kertas). Kertasnya digambar di belakang
    // roti asli, jadi besar kertas bisa diatur tanpa mengubah besar roti.
    private bool adaKertas;
    private Sprite gambarKertas;
    private void PasangKertasBurger()
    {
        gambarKertas = Resources.Load<Sprite>("Burger/Roti_Kertas");
        adaKertas = gambarKertas != null;
        PasangIrisanCabai();
        KecilkanDiBurger("ASET_TOMAT", 0.8f);
        KecilkanDiBurger("ASET_TELUR", 0.8f);
        KecilkanDiBurger("ASET_HAM", 0.8f);
        KecilkanDiBurger("ASET_Selada", 0.8f);
        KecilkanDiBurger("ASET_BACON", 0.8f);
        KecilkanDiBurger("ASET_BAWANG", 0.85f);   // dikalikan lagi dengan Ukuran 0,8 di daftar item = 0,68
    }

    // Mengecilkan satu bahan hanya di dalam burger (gambar di nampan dan kertas pesanan tetap).
    private void KecilkanDiBurger(string nama, float pengali)
    {
        foreach (GameObject bahan in fillings)
        {
            if (!bahan.name.Equals(nama, System.StringComparison.OrdinalIgnoreCase)) continue;
            GambarDiBurger g = bahan.GetComponent<GambarDiBurger>();
            if (g == null) g = bahan.AddComponent<GambarDiBurger>();
            g.pengaliUkuran = pengali;
        }
    }

    // Cabai tampil utuh di nampan bahan, tapi sebagai irisan di burger dan kertas pesanan.
    private void PasangIrisanCabai()
    {
        Sprite irisan = Resources.Load<Sprite>("Burger/Cabai_Iris");
        if (irisan == null) return;
        foreach (GameObject bahan in fillings)
        {
            if (!bahan.name.Equals("ASET_CABAI", System.StringComparison.OrdinalIgnoreCase)) continue;
            GambarDiBurger g = bahan.GetComponent<GambarDiBurger>();
            if (g == null) g = bahan.AddComponent<GambarDiBurger>();
            g.gambar = irisan;
            g.pengaliUkuran = 0.7f;   // irisan di burger: 1 = selebar bahan lain
            g.hanyaDiBurger = true;   // kertas pesanan tetap memakai gambar cabai utuh
        }
    }

    private void TambahKertas(GameObject roti)
    {
        if (gambarKertas == null) return;
        SpriteRenderer rotiSr = roti.GetComponent<SpriteRenderer>();
        GameObject kertas = new GameObject("Kertas_Burger");
        kertas.transform.SetParent(roti.transform, false);

        float skala = lebarBurger * pengaliKertas / gambarKertas.bounds.size.x;
        Vector3 induk = roti.transform.localScale;
        kertas.transform.localScale = new Vector3(skala / induk.x, skala / induk.y, 1f);
        kertas.transform.localPosition = new Vector3(0f, -0.12f / induk.y, 0f);

        SpriteRenderer sr = kertas.AddComponent<SpriteRenderer>();
        sr.sprite = gambarKertas;
        sr.sharedMaterial = rotiSr.sharedMaterial;
        sr.sortingLayerID = rotiSr.sortingLayerID;
        sr.sortingOrder = rotiSr.sortingOrder - 1;
    }

    private Vector3 IkonScale(GameObject slot)
    {
        GambarDiBurger g = slot.GetComponent<GambarDiBurger>();
        if (g != null && g.gambar != null && !g.hanyaDiBurger) return Vector3.one * g.skalaIkonPesanan * orderSize;
        return slotScales[slot] * orderSize;
    }

    private string Pretty(GameObject slot)
    {
        string awalan = IsSamping(slot.name) ? sampingPrefix : slotPrefix;
        return slot.name.Substring(awalan.Length).Replace('_', ' ');
    }

    private static void SetAlpha(GameObject go, float a)
    {
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        Color c = sr.color;
        c.a = a;
        sr.color = c;
    }

    // ---- Tanda centang (pesanan benar) dan silang (salah) di kertas pesanan ----
    [Header("Tanda centang dan silang di kertas pesanan")]
    [Tooltip("Geser dari tengah kertas, satuan dunia. x positif = kanan, y positif = atas.")]
    [SerializeField] private Vector2 geserTanda = Vector2.zero;
    [Tooltip("1 = ukuran standar. Naikkan untuk memperbesar.")]
    [SerializeField] private float skalaTanda = 1f;

    private static Sprite spBenar, spSalah;
    private readonly List<GameObject> tandaPesanan = new List<GameObject>();

    private static float JarakKeRuas(float px, float py, float ax, float ay, float bx, float by)
    {
        float vx = bx - ax, vy = by - ay;
        float t = Mathf.Clamp01(((px - ax) * vx + (py - ay) * vy) / (vx * vx + vy * vy));
        float dx = px - (ax + t * vx), dy = py - (ay + t * vy);
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    // Centang hijau atau silang merah berpinggir cokelat, dibuat dari kode dengan tepi halus (anti-alias).
    private static Sprite BuatTanda(bool benar)
    {
        const int n = 256;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, true);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color tinta = new Color32(58, 23, 9, 255);
        Color isi = benar ? new Color32(61, 190, 74, 255) : new Color32(214, 52, 52, 255);
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float g = benar
                    ? Mathf.Min(JarakKeRuas(x, y, 24f, 132f, 88f, 60f), JarakKeRuas(x, y, 88f, 60f, 236f, 224f))
                    : Mathf.Min(JarakKeRuas(x, y, 24f, 232f, 232f, 24f), JarakKeRuas(x, y, 24f, 24f, 232f, 232f));
                float luar = Mathf.Clamp01(11f - g + 0.5f);   // pinggir cokelat, tepi 1 piksel halus
                float dalam = Mathf.Clamp01(8f - g + 0.5f);   // isi berwarna
                Color c = Color.Lerp(tinta, isi, dalam);
                c.a = luar;
                px[y * n + x] = c;
            }
        tex.SetPixels(px);
        tex.Apply(true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
    // Menaruh tanda di posisi dunia; lama > 0 = hilang sendiri, lama <= 0 = tetap sampai pesanan berikutnya.
    private void TaruhTanda(bool benar, Vector3 posisi, float ukuran, float lama)
    {
        if (spBenar == null) spBenar = BuatTanda(true);
        if (spSalah == null) spSalah = BuatTanda(false);

        GameObject go = new GameObject(benar ? "Tanda_Benar" : "Tanda_Salah");
        go.transform.position = new Vector3(posisi.x + geserTanda.x, posisi.y + geserTanda.y, 0f);
        float s = ukuran * skalaTanda / 2.56f;
        // Tanda dibuat di dalam kertas pesanan (sekitar setengah lebarnya), bukan menempel di satu bahan.
        Vector3 pusatKotak; float lebarKotak;
        if (AmbilLetakTanda(out pusatKotak, out lebarKotak))
            s = lebarKotak / (0.83f * 2.56f);   // tanda memenuhi kotak
        else if (papan != null)
        {
            SpriteRenderer sp = papan.GetComponent<SpriteRenderer>();
            if (sp != null) s = 0.62f * skalaTanda * Mathf.Min(sp.bounds.size.x, sp.bounds.size.y) / 2.56f;   // masuk di dalam kertas, tidak keluar bingkai
        }
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = new Vector3(s, s, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = benar ? spBenar : spSalah;
        sr.sortingOrder = 300;
        if (orderIcons.Count > 0 && orderIcons[0] != null)
            sr.sortingLayerID = orderIcons[0].GetComponent<SpriteRenderer>().sortingLayerID;
        StartCoroutine(PopIn(go.transform));
        if (lama > 0f) Destroy(go, lama);
        else tandaPesanan.Add(go);
    }

    // Kotak hijau di Scene view menunjukkan letak dan ukuran centang dan silang (hanya saat objek ini dipilih).
    private void OnDrawGizmosSelected()
    {
        GameObject kertas = GameObject.Find("Kertas_Pesanan");
        if (kertas == null) return;
        SpriteRenderer sp = kertas.GetComponent<SpriteRenderer>();
        if (sp == null) return;
        Vector3 pusat = sp.bounds.center + new Vector3(geserTanda.x, geserTanda.y, 0f);
        float sisi = 0.62f * skalaTanda * Mathf.Min(sp.bounds.size.x, sp.bounds.size.y);
        Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 1f);
        Gizmos.DrawWireCube(pusat, new Vector3(sisi, sisi, 0f));
    }

    // Kotak "Tanda_Letak" di scene (kalau ada) menentukan letak dan ukuran tanda; gambarnya sendiri disembunyikan saat Play.
    private Transform letakTanda;
    private bool sudahCariLetakTanda;
    private bool AmbilLetakTanda(out Vector3 pusat, out float lebar)
    {
        pusat = Vector3.zero;
        lebar = 0f;
        if (letakTanda == null && !sudahCariLetakTanda)
        {
            sudahCariLetakTanda = true;
            GameObject g = GameObject.Find("Tanda_Letak");
            if (g != null)
            {
                letakTanda = g.transform;
                SpriteRenderer sr = g.GetComponent<SpriteRenderer>();
                if (sr != null) sr.enabled = false;
            }
        }
        if (letakTanda == null) return false;
        SpriteRenderer gb = letakTanda.GetComponent<SpriteRenderer>();
        pusat = letakTanda.position;
        lebar = gb != null && gb.sprite != null ? gb.sprite.bounds.size.x * letakTanda.lossyScale.x : letakTanda.lossyScale.x;
        return true;
    }

    private Vector3 TengahPesanan()
    {
        Vector3 pusatLetak; float lebarLetak;
        if (AmbilLetakTanda(out pusatLetak, out lebarLetak)) return new Vector3(pusatLetak.x, pusatLetak.y, 0f);
        Vector3 jumlah = Vector3.zero;
        int n = 0;
        foreach (GameObject ikon in orderIcons)
            if (ikon != null && !IsSamping(order[orderIcons.IndexOf(ikon)].name)) { jumlah += ikon.transform.position; n++; }
        return n > 0 ? jumlah / n : Vector3.zero;
    }

    private readonly Dictionary<GameObject, int> kedipTerakhir = new Dictionary<GameObject, int>();

    // Warna slot saat tidak berkedip: gelap kalau terkunci, kalau tidak warna aslinya.
    private Color WarnaNormal(GameObject slot, SpriteRenderer sr)
    {
        Color asli;
        if (!warnaAsli.TryGetValue(slot, out asli)) { asli = sr.color; warnaAsli[slot] = asli; }
        return terkunci.Contains(slot) ? new Color(0.32f, 0.32f, 0.32f, asli.a) : asli;
    }

    // Kedip merah. Warna asli diambil dari catatan, bukan dari warna sekarang, jadi klik beruntun
    // tidak membuat bahan tersangkut merah.
    private IEnumerator FlashRed(GameObject slot)
    {
        SpriteRenderer sr = slot.GetComponent<SpriteRenderer>();
        Color normal = WarnaNormal(slot, sr);
        int nomor;
        kedipTerakhir.TryGetValue(slot, out nomor);
        nomor++;
        kedipTerakhir[slot] = nomor;
        sr.color = new Color(1f, 0.4f, 0.4f, normal.a);
        yield return new WaitForSeconds(0.2f);
        if (kedipTerakhir[slot] == nomor && sr != null) sr.color = WarnaNormal(slot, sr);   // hanya kedipan terakhir yang memulihkan
    }
    // Item di nampan mengecil sebentar lalu kembali, seperti tombol ditekan.
    private IEnumerator PressSlot(Transform target, Vector3 normal)
    {
        Vector3 small = normal * pressScale;
        float half = pressDuration * 0.5f;
        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            target.localScale = Vector3.Lerp(normal, small, t / half);
            yield return null;
        }
        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            target.localScale = Vector3.Lerp(small, normal, t / half);
            yield return null;
        }
        target.localScale = normal;
    }

    // Item di meja muncul dari kecil, sedikit kebesaran, lalu ukuran normal.
    private IEnumerator PopIn(Transform target)
    {
        Vector3 finalScale = target.localScale;
        Vector3 bigScale = finalScale * popOvershoot;
        float half = popDuration * 0.6f;
        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            if (target == null) yield break;
            target.localScale = Vector3.Lerp(Vector3.zero, bigScale, t / half);
            yield return null;
        }
        for (float t = 0f; t < popDuration - half; t += Time.deltaTime)
        {
            if (target == null) yield break;
            target.localScale = Vector3.Lerp(bigScale, finalScale, t / (popDuration - half));
            yield return null;
        }
        if (target != null) target.localScale = finalScale;
    }

    // ---------- Tutorial Hari 1: panah ke bawah di atas bahan yang harus diklik berikutnya ----------
    [Header("Tutorial Hari 1")]
    [SerializeField] private int tutorialJumlahBurger = 2;     // panah hilang setelah sekian burger benar
    [SerializeField] private float panahUkuran = 0.8f;         // lebar panah di dunia
    [SerializeField] private float panahJarak = 0.12f;         // jarak ujung panah ke atas bahan
    private int burgerSelesaiTutorial;
    private Transform panah;

    private void PerbaruiPanah()
    {
        bool aktif = DataLevel.LevelDipilih == 1 && burgerSelesaiTutorial < tutorialJumlahBurger
                     && !busy && !Selesai && !Menutup && !PanelHari.Terbuka && !MenuJeda.Terbuka
                     && burger.Count < order.Count;
        GameObject sasaran = aktif ? order[burger.Count] : null;
        Collider2D kol = sasaran != null ? sasaran.GetComponent<Collider2D>() : null;
        if (kol == null)
        {
            if (panah != null) panah.gameObject.SetActive(false);
            if (gelap != null) gelap.gameObject.SetActive(false);
            return;
        }
        if (panah == null) BuatPanah();
        if (gelap == null) BuatGelap();
        panah.gameObject.SetActive(true);
        Bounds b = kol.bounds;
        float goyang = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 0.18f;
        panah.position = new Vector3(b.center.x, b.max.y + panahJarak + goyang, 0f);

        // Layar digelapkan, hanya bahan yang harus diklik yang tetap terang.
        float jari = Mathf.Max(b.size.x, b.size.y) * 0.75f;
        float sisi = jari / 60f * 256f;   // lubang di tekstur berjari-jari 60 dari 256 piksel
        Vector3 tujuan = new Vector3(b.center.x, b.center.y, 0f);
        if (!gelap.gameObject.activeSelf) gelap.position = tujuan;
        gelap.gameObject.SetActive(true);
        gelap.position = Vector3.Lerp(gelap.position, tujuan, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        gelap.localScale = new Vector3(sisi, sisi, 1f);   // anak-anaknya ikut terskala
    }

    private Transform gelap;

    private static int LayerPalingAtas()
    {
        SortingLayer[] semua = SortingLayer.layers;
        return semua.Length > 0 ? semua[semua.Length - 1].id : 0;
    }

    // Lapisan gelap: satu gambar dengan lubang lunak di tengah, dikelilingi empat kotak gelap besar.
    // Skala induk = sisi gambar lubang (satuan dunia); anak memakai satuan relatif terhadap sisi itu.
    private void BuatGelap()
    {
        const int N = 256;
        Color32[] piksel = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f));
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(60f, 86f, d)) * 0.78f;
                piksel[y * N + x] = new Color(0f, 0f, 0f, a);
            }
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.SetPixels32(piksel);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        Sprite lubang = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);   // lebar 1 satuan

        Texture2D putih = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        putih.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.78f));
        putih.Apply();
        Sprite kotak = Sprite.Create(putih, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);   // 1 satuan

        int layer = LayerPalingAtas();
        GameObject induk = new GameObject("Gelap_Tutorial");
        SpriteRenderer sr = induk.AddComponent<SpriteRenderer>();
        sr.sprite = lubang; sr.sortingLayerID = layer; sr.sortingOrder = 100;

        float[,] tata = { { -50.5f, 0f, 100f, 200f }, { 50.5f, 0f, 100f, 200f }, { 0f, 50.5f, 1f, 100f }, { 0f, -50.5f, 1f, 100f } };   // atas dan bawah selebar gambar lubang, supaya tidak ada yang bertumpuk
        for (int i = 0; i < 4; i++)
        {
            GameObject k = new GameObject("Sisi_" + i);
            k.transform.SetParent(induk.transform, false);
            k.transform.localPosition = new Vector3(tata[i, 0], tata[i, 1], 0f);
            k.transform.localScale = new Vector3(tata[i, 2], tata[i, 3], 1f);
            SpriteRenderer ks = k.AddComponent<SpriteRenderer>();
            ks.sprite = kotak; ks.sortingLayerID = layer; ks.sortingOrder = 100;
        }
        gelap = induk.transform;
    }

    private void BuatPanah()
    {
        const int W = 128, H = 160, R = 5;
        float[,] cov = new float[W, H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int dalam = 0;
                for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                    {
                        float px = x + (sx + 0.5f) / 4f, py = y + (sy + 0.5f) / 4f;
                        bool batang = px >= 46f && px <= 82f && py >= 72f && py <= 150f;
                        bool kepala = py >= 8f && py <= 72f && Mathf.Abs(px - 64f) <= (py - 8f) / 64f * 50f;
                        if (batang || kepala) dalam++;
                    }
                cov[x, y] = dalam / 16f;
            }
        Color32[] piksel = new Color32[W * H];
        Color isi = new Color(0.93f, 0.16f, 0.13f), garis = new Color(0.30f, 0.04f, 0.03f);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float c = cov[x, y], d = c;
                for (int dy = -R; dy <= R && d < 1f; dy++)
                    for (int dx = -R; dx <= R; dx++)
                    {
                        if (dx * dx + dy * dy > R * R) continue;
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                        if (cov[nx, ny] > d) d = cov[nx, ny];
                    }
                Color warna = d > 0f ? Color.Lerp(garis, isi, c / d) : garis;
                warna.a = d;
                piksel[y * W + x] = warna;
            }
        Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.SetPixels32(piksel);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();
        Sprite spr = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 100f);

        GameObject go = new GameObject("Panah_Tutorial");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        sr.sortingLayerID = LayerPalingAtas();
        sr.sortingOrder = 200;   // di atas lapisan gelap
        go.transform.localScale = Vector3.one * (panahUkuran / (W / 100f));
        panah = go.transform;
    }

    // Bekerja dengan Input System baru (default Unity 6) maupun Input Manager lama.
    private bool ClickedThisFrame(out Vector2 screenPos)
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        { screenPos = mouse.position.ReadValue(); return true; }
        var touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
        { screenPos = touch.primaryTouch.position.ReadValue(); return true; }
#else
        if (Input.GetMouseButtonDown(0))
        { screenPos = Input.mousePosition; return true; }
#endif
        screenPos = default;
        return false;
    }
}
