using UnityEngine;
using TMPro;

public class BarLevel : MonoBehaviour
{
    public SpriteRenderer isiBarLevel;   // objek bar hijau
    public TMP_Text teksTarget;          // tulisan "1/20"
    public int target = 60;              // dalam poin; diatur per level (jumlah burger x poin per burger)
    public int poinPerBurger = 3;        // tiap burger benar menambah sekian poin
    public float kecepatanIsi = 2f;
    public float kecepatanAngka = 18f;   // poin per detik saat angka berjalan naik
    public float besarLonjakan = 1.35f;  // tulisan membesar sebentar tiap poin bertambah

    float angkaTampil;
    float lonjakan;
    Vector3 skalaTeksAwal = Vector3.one;

    public int Progres { get; private set; }
    public bool TargetTercapai { get; private set; }
    public int Total { get { return Progres + BurgerEkstra * poinPerBurger; } }   // termasuk bonus
    public int BurgerEkstra { get; private set; }   // burger bonus setelah target tercapai
    public event System.Action SaatTargetTercapai;

    Vector3 skalaAwal;
    float tepiKiri;
    float jarakPivotKeKiri;
    float porsiTampil;

    static bool sudahDaftar;

    // Membuat BarLevel otomatis kalau belum terpasang di scene permainan. Dijalankan juga setiap
    // scene selesai dimuat, supaya level yang dimuat ulang tetap punya BarLevel.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BuatOtomatis()
    {
        if (!sudahDaftar)
        {
            sudahDaftar = true;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) => PastikanAda();
        }
        PastikanAda();
    }

    static void PastikanAda()
    {
        if (FindAnyObjectByType<BarLevel>() != null) return;
        if (GameObject.Find("ASET_ROTI_BAWAH") == null) return;   // hanya di scene permainan
        new GameObject("BarLevel (otomatis)").AddComponent<BarLevel>();
    }

    void Start()
    {
        // Kalau kotak Teks Target kosong, cari tulisan bernama "Teks_Target" di scene.
        if (teksTarget == null)
        {
            GameObject teks = GameObject.Find("Teks_Target");
            if (teks != null) teksTarget = teks.GetComponent<TMP_Text>();
            if (teksTarget == null)
                Debug.LogWarning("BarLevel: tulisan bernama Teks_Target tidak ditemukan.");
        }

        if (isiBarLevel)
        {
            Transform t = isiBarLevel.transform;
            skalaAwal = t.localScale;
            tepiKiri = isiBarLevel.bounds.min.x;
            jarakPivotKeKiri = t.position.x - tepiKiri;
        }
        if (teksTarget) skalaTeksAwal = teksTarget.transform.localScale;
        AturBar(0f);
        PerbaruiTeks();
    }

    void Update()
    {
        // Angka berjalan naik satu per satu, tulisan membesar sebentar lalu kembali.
        if (teksTarget)
        {
            if (angkaTampil < Total)
            {
                int lama = Mathf.FloorToInt(angkaTampil);
                angkaTampil = Mathf.MoveTowards(angkaTampil, Total, kecepatanAngka * Time.deltaTime);
                if (Mathf.FloorToInt(angkaTampil) != lama) { lonjakan = 1f; PerbaruiTeks(); }
            }
            if (lonjakan > 0f)
            {
                lonjakan = Mathf.MoveTowards(lonjakan, 0f, 4f * Time.deltaTime);
                teksTarget.transform.localScale = skalaTeksAwal * (1f + (besarLonjakan - 1f) * lonjakan);
            }
        }

        float tujuan = Mathf.Clamp01((float)Progres / Mathf.Max(1, target));
        if (Mathf.Approximately(porsiTampil, tujuan)) return;

        porsiTampil = Mathf.MoveTowards(porsiTampil, tujuan, kecepatanIsi * Time.deltaTime);
        AturBar(porsiTampil);
    }

    // Dipakai HudAtas untuk memindahkan angka ke tulisan di strip atas.
    public void PasangTeks(TMP_Text baru)
    {
        if (teksTarget == baru) return;
        teksTarget = baru;
        skalaTeksAwal = baru != null ? baru.transform.localScale : Vector3.one;
        PerbaruiTeks();
    }

    // Panggil ini setiap satu burger benar
    public void BurgerBenar()
    {
        // Setelah target tercapai level jalan terus sampai waktu habis; burger berikutnya dihitung sebagai bonus.
        if (TargetTercapai)
        {
            BurgerEkstra++;
            PerbaruiTeks();
            lonjakan = 1f;
            return;
        }

        Progres = Mathf.Min(target, Progres + poinPerBurger);

        if (Progres >= target)
        {
            TargetTercapai = true;
            Debug.Log("Target tercapai, bendera diraih");
            SaatTargetTercapai?.Invoke();
        }
    }

    public void UlangDariNol()
    {
        Progres = 0;
        BurgerEkstra = 0;
        angkaTampil = 0f;
        TargetTercapai = false;
        PerbaruiTeks();
    }

    // Mengubah target level. Diisi jumlah burger; targetnya dihitung dalam poin.
    public void AturTarget(int jumlahBurger)
    {
        target = Mathf.Max(1, jumlahBurger) * Mathf.Max(1, poinPerBurger);
        PerbaruiTeks();
    }

    void PerbaruiTeks()
    {
        if (!teksTarget) return;
        int angka = Mathf.FloorToInt(angkaTampil);
        // Melewati target: angka depan hijau, "/target" di belakang tetap warna biasa.
        teksTarget.text = angka > target
            ? "<color=#3DBE4A>" + angka + "</color>/" + target
            : angka + "/" + target;
    }

    // Mengisi bar dari kiri, apa pun letak pivot gambarnya
    void AturBar(float porsi)
    {
        if (!isiBarLevel) return;

        Transform t = isiBarLevel.transform;
        t.localScale = new Vector3(skalaAwal.x * porsi, skalaAwal.y, skalaAwal.z);

        Vector3 p = t.position;
        p.x = tepiKiri + jarakPivotKeKiri * porsi;
        t.position = p;
    }

    [ContextMenu("Tes: satu burger benar")]
    void TesBurger() { BurgerBenar(); }
}