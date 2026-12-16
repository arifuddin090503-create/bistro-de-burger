using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum KeadaanLevel { Terkunci, Terbuka, Selesai }

// Satu kartu level di layar: gambar kartu, nomor, tiga bintang, gembok, dan centang.
[System.Serializable]
public class KartuLevel
{
    public int nomor;
    public Image kartu;
    public TMP_Text teksNomor;
    public Image[] bintang = new Image[3];
    public Image gembok;
    public Image centang;
    public Button tombol;
}

// Layar Pilih Level. Dipasang otomatis oleh Tools > Buat Layar Pilih Level.
public class PilihLevel : MonoBehaviour
{
    [Header("Kartu level")]
    public List<KartuLevel> kartu = new List<KartuLevel>();

    [Header("Angka di bagian atas layar")]
    public TMP_Text teksKoin;
    public TMP_Text teksTotalBintang;

    [Header("Gambar yang berganti sesuai keadaan")]
    public Sprite kartuTerbuka;
    public Sprite kartuTerkunci;
    public Sprite bintangIsi;
    public Sprite bintangKosong;

    [Header("Gaya teks nomor level (material TextMeshPro)")]
    public Material gayaTerbuka;    // cokelat tua, di atas kertas krem
    public Material gayaTerkunci;   // krem bergaris, di atas kertas gelap

    [Header("Pindah layar")]
    public string namaSceneGame = "BURGER 3";
    public string namaSceneMenu = "";          // isi kalau nanti ada menu utama
    public Button tombolKembali;
    public Button tombolHalaman;

    // Terlihat 10 kartu sekaligus; sisanya ada di sebelah kanan dan digeser masuk.
    public const int KartuPerHalaman = 10;
    const float JarakGeser = 1380f;
    GeserHari geser;

    void Start()
    {
        SiapkanGeser();

        foreach (KartuLevel k in kartu)
        {
            if (k.tombol == null) continue;
            int nomor = k.nomor;
            TombolKenyal lama = k.tombol.GetComponent<TombolKenyal>();
            if (lama != null) Destroy(lama);   // diganti efek timbul
            if (k.tombol.GetComponent<TombolTimbul>() == null) k.tombol.gameObject.AddComponent<TombolTimbul>();
            k.tombol.onClick.AddListener(() => { Suara.Klik(); Pilih(nomor); });
        }
        if (tombolKembali != null) tombolKembali.onClick.AddListener(() => { Suara.Klik(); Kembali(); });
        if (tombolHalaman != null) tombolHalaman.onClick.AddListener(() => { Suara.Klik(); GeserLewatPanah(); });

        Segarkan();
    }

    // Membuat bingkai geser, menyalin kartu sampai 20, dan menaruhnya berderet ke kanan.
    void SiapkanGeser()
    {
        int dasar = kartu.Count;
        if (dasar == 0 || kartu[0].kartu == null) return;

        // bingkai: kartu di luar kotak ini tidak terlihat
        GameObject bingkaiGo = new GameObject("Bingkai_Geser", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        RectTransform bingkai = (RectTransform)bingkaiGo.transform;
        bingkai.SetParent(transform, false);
        bingkai.SetSiblingIndex(kartu[0].kartu.transform.GetSiblingIndex());
        bingkai.sizeDelta = new Vector2(JarakGeser, 660f);
        bingkai.anchoredPosition = new Vector2(0f, -70f);
        bingkaiGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);   // supaya sela kartu bisa diseret

        RectTransform isi = (RectTransform)new GameObject("Isi", typeof(RectTransform)).transform;
        isi.SetParent(bingkai, false);
        isi.sizeDelta = new Vector2(1920f, 1080f);
        isi.anchoredPosition = new Vector2(0f, 70f);

        foreach (KartuLevel k in kartu) k.kartu.transform.SetParent(isi, false);

        for (int i = dasar; i < DataLevel.JumlahLevel; i++)
        {
            KartuLevel contoh = kartu[i % dasar];
            GameObject salinan = Instantiate(contoh.kartu.gameObject, isi);
            salinan.name = "Level_" + (i + 1);
            ((RectTransform)salinan.transform).anchoredPosition =
                ((RectTransform)contoh.kartu.transform).anchoredPosition + new Vector2(JarakGeser * (i / dasar), 0f);
            kartu.Add(BacaKartu(salinan.transform, i + 1));
        }

        geser = bingkaiGo.AddComponent<GeserHari>();
        geser.saatPindah = BalikPanah;
        geser.Siapkan(isi, JarakGeser, (DataLevel.JumlahLevel + dasar - 1) / dasar, (HariIni() - 1) / dasar);
    }

    static KartuLevel BacaKartu(Transform akar, int nomor)
    {
        KartuLevel k = new KartuLevel();
        k.nomor = nomor;
        k.kartu = akar.GetComponent<Image>();
        k.tombol = akar.GetComponent<Button>();
        k.teksNomor = akar.Find("Nomor").GetComponent<TMP_Text>();
        for (int b = 0; b < 3; b++) k.bintang[b] = akar.Find("Bintang_" + (b + 1)).GetComponent<Image>();
        k.gembok = akar.Find("Gembok").GetComponent<Image>();
        k.centang = akar.Find("Centang").GetComponent<Image>();
        return k;
    }

    // Di ujung kanan panahnya menghadap ke kiri.
    void BalikPanah(int posisi)
    {
        if (tombolHalaman == null) return;
        Vector3 skala = new Vector3(posisi > 0 ? -1f : 1f, 1f, 1f);
        tombolHalaman.transform.localScale = skala;
        TombolKenyal kenyal = tombolHalaman.GetComponent<TombolKenyal>();
        if (kenyal != null) kenyal.Ingat(skala);
    }
    // Menggambar ulang semua kartu dari data kemajuan pemain.
    public void Segarkan()
    {
        int terbuka = DataLevel.TerbukaSampai;

        int hariIni = HariIni();

        foreach (KartuLevel k in kartu)
        {
            KeadaanLevel keadaan = k.nomor > terbuka ? KeadaanLevel.Terkunci
                                 : (k.nomor < terbuka ? KeadaanLevel.Selesai : KeadaanLevel.Terbuka);
            bool terkunci = keadaan == KeadaanLevel.Terkunci;

            if (k.kartu != null) k.kartu.sprite = terkunci ? kartuTerkunci : kartuTerbuka;

            if (k.teksNomor != null)
            {
                k.teksNomor.text = k.nomor.ToString();
                Material gaya = terkunci ? gayaTerkunci : gayaTerbuka;
                if (gaya != null) k.teksNomor.fontSharedMaterial = gaya;
            }

            if (k.gembok != null) k.gembok.gameObject.SetActive(terkunci);
            if (k.centang != null) k.centang.gameObject.SetActive(keadaan == KeadaanLevel.Selesai);

            int isi = DataLevel.Bintang(k.nomor);
            for (int i = 0; i < k.bintang.Length; i++)
            {
                if (k.bintang[i] == null) continue;
                k.bintang[i].gameObject.SetActive(!terkunci);
                k.bintang[i].sprite = i < isi ? bintangIsi : bintangKosong;
            }

            if (k.tombol != null) k.tombol.interactable = !terkunci;

            if (Application.isPlaying)
            {
                bool sekarang = k.nomor == hariIni;
                if (sekarang && k.centang != null) k.centang.gameObject.SetActive(false);
                HiasanHari.Atur(k, gayaTerkunci, !terkunci, sekarang);   // krem bergaris
            }
        }

        if (teksKoin != null) teksKoin.text = DataLevel.Koin.ToString();
        if (teksTotalBintang != null)
            teksTotalBintang.text = DataLevel.TotalBintang() + " / " + (DataLevel.JumlahLevel * 3);
    }

    // Hari yang akan dimainkan: level terbuka pertama yang belum punya bintang.
    static int HariIni()
    {
        int hari = 1;
        while (hari < DataLevel.TerbukaSampai && DataLevel.Bintang(hari) > 0) hari++;
        return hari;
    }

    void Pilih(int nomor)
    {
        if (nomor > DataLevel.TerbukaSampai) return;

        DataLevel.LevelDipilih = nomor;
        PlayerPrefs.Save();

        if (Application.CanStreamedLevelBeLoaded(namaSceneGame))
            TransisiBurger.Pindah(namaSceneGame);
        else
            Debug.LogWarning("PilihLevel: scene \"" + namaSceneGame + "\" belum ada di Build Settings.");
    }

    void Kembali()
    {
        if (!string.IsNullOrEmpty(namaSceneMenu) && Application.CanStreamedLevelBeLoaded(namaSceneMenu))
            SceneManager.LoadScene(namaSceneMenu);
        else
            Debug.Log("PilihLevel: belum ada menu utama untuk kembali.");
    }

    void GeserLewatPanah()
    {
        if (geser != null) geser.Pindah((geser.Posisi + 1) % geser.jumlah);
    }
    // Klik kanan judul komponen di Inspector untuk memakai perintah ini.
    [ContextMenu("Isi data contoh (level 1 selesai, 97 koin)")]
    void IsiDataContoh()
    {
        DataLevel.Hapus();
        DataLevel.LevelSelesai(1, 3, 97);
        Segarkan();
    }

    [ContextMenu("Hapus semua data kemajuan")]
    void HapusData()
    {
        DataLevel.Hapus();
        Segarkan();
    }
}

// Kartu atau tombol "timbul" saat kursor di atasnya: membesar, naik sedikit, miring pelan, lalu mengecil saat ditekan.
// Menggantikan TombolKenyal pada kartu level.
public class TombolTimbul : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float besar = 1.1f;      // ukuran saat kursor di atas
    public float naik = 14f;        // geser ke atas (piksel kanvas)
    public float miring = 1.8f;     // derajat goyang

    Vector3 skalaAwal;
    Vector2 posisiAwal;
    RectTransform rt;
    Button tombol;
    bool disentuh, ditekan;
    float sekarang = 1f;

    void Awake()
    {
        rt = transform as RectTransform;
        tombol = GetComponent<Button>();
        skalaAwal = transform.localScale;
        if (rt != null) posisiAwal = rt.anchoredPosition;
    }

    bool Aktif { get { return tombol == null || tombol.interactable; } }

    public void OnPointerEnter(PointerEventData e)
    {
        if (!Aktif) return;
        disentuh = true;
        transform.SetAsLastSibling();   // tampil di atas kartu di sebelahnya
        Suara.Sentuh();
    }
    public void OnPointerExit(PointerEventData e) { disentuh = false; ditekan = false; }
    public void OnPointerDown(PointerEventData e) { if (Aktif) ditekan = true; }
    public void OnPointerUp(PointerEventData e) { ditekan = false; }

    void Update()
    {
        float tujuan = !Aktif ? 1f : (ditekan ? 0.95f : (disentuh ? besar : 1f));
        sekarang += (tujuan - sekarang) * (1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
        float angkat = Mathf.Clamp01((sekarang - 1f) / Mathf.Max(0.01f, besar - 1f));

        transform.localScale = skalaAwal * sekarang;
        if (rt != null) rt.anchoredPosition = posisiAwal + new Vector2(0f, naik * angkat);
        transform.localRotation = Quaternion.Euler(0f, 0f, disentuh ? Mathf.Sin(Time.unscaledTime * 6f) * miring * angkat : 0f);
    }

    void OnDisable()
    {
        disentuh = ditekan = false;
        sekarang = 1f;
        if (skalaAwal != Vector3.zero) transform.localScale = skalaAwal;
        if (rt != null) rt.anchoredPosition = posisiAwal;
        transform.localRotation = Quaternion.identity;
    }
}

// Tombol mengecil sebentar saat ditekan.
public class TombolKenyal : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float skalaTekan = 0.94f;
    Vector3 skalaAwal = Vector3.one;
    bool siap;

    void Awake()
    {
        skalaAwal = transform.localScale;
        siap = true;
    }

    // Dipakai kalau ukuran dasarnya diubah lewat kode (misalnya panah dibalik).
    public void Ingat(Vector3 skala) { skalaAwal = skala; siap = true; }

    public void OnPointerDown(PointerEventData eventData) { if (siap) transform.localScale = skalaAwal * skalaTekan; }
    public void OnPointerUp(PointerEventData eventData) { if (siap) transform.localScale = skalaAwal; }
    public void OnPointerExit(PointerEventData eventData) { if (siap) transform.localScale = skalaAwal; }
    void OnDisable() { if (siap) transform.localScale = skalaAwal; }
}
