using UnityEngine;

// Tabung kesabaran pelanggan: isinya turun seiring waktu pesanan berjalan,
// berganti hijau, kuning, lalu merah. Saat habis, pesanan gagal (diatur BurgerManager).
public class TabungKesabaran : MonoBehaviour
{
    [Header("Isi tabung yang menyusut")]
    public SpriteRenderer isi;

    [Header("Gambar isi per keadaan")]
    public Sprite hijau;
    public Sprite kuning;
    public Sprite merah;

    [Header("Waktu")]
    [Tooltip("Berapa detik pemain punya waktu untuk satu pesanan")]
    public float detikPerPesanan = 20f;
    [Range(0f, 1f)] public float batasKuning = 0.66f;
    [Range(0f, 1f)] public float batasMerah = 0.33f;

    BurgerManager manager;
    Vector3 skalaAwal;
    float dasarLokal;

    void Start()
    {
        if (isi == null || isi.sprite == null) return;

        Transform t = isi.transform;
        skalaAwal = t.localScale;
        // Posisi tepi bawah isi (tetap di tempat saat isi menyusut).
        dasarLokal = t.localPosition.y + isi.sprite.bounds.min.y * skalaAwal.y;
    }

    void Update()
    {
        if (manager == null)
        {
            manager = FindAnyObjectByType<BurgerManager>();
            if (manager == null) return;
        }

        // Angka di panel kanan langsung berlaku, juga saat Play.
        manager.BatasWaktuPesanan = detikPerPesanan;

        float sisa = manager.BurgerBaruSelesai ? 1f : manager.SisaPesanan01;
        Atur(sisa);
    }

    void Atur(float porsi)
    {
        if (isi == null || isi.sprite == null) return;

        Sprite tujuan = hijau;
        if (porsi <= batasMerah) tujuan = merah;
        else if (porsi <= batasKuning) tujuan = kuning;
        if (tujuan != null && isi.sprite != tujuan) isi.sprite = tujuan;

        Transform t = isi.transform;
        t.localScale = new Vector3(skalaAwal.x, skalaAwal.y * porsi, skalaAwal.z);

        Vector3 p = t.localPosition;
        p.y = dasarLokal - isi.sprite.bounds.min.y * skalaAwal.y * porsi;
        t.localPosition = p;
    }
}
