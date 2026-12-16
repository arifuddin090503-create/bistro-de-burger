using UnityEngine;

public class BarWaktu : MonoBehaviour
{
    public SpriteRenderer isiBarWaktu;   // objek bar kuning
    public float durasiDetik = 60f;
    public bool mulaiOtomatis = true;

    public float SisaWaktu { get; private set; }
    public event System.Action SaatWaktuHabis;

    bool berjalan;
    Vector3 skalaAwal;
    Color warnaAwal;
    bool warnaDisimpan;

    void Start()
    {
        SisaWaktu = durasiDetik;
        berjalan = mulaiOtomatis;

        if (isiBarWaktu)
            skalaAwal = isiBarWaktu.transform.localScale;
    }

    void Update()
    {
        if (!berjalan) return;

        float sebelum = SisaWaktu;
        SisaWaktu = Mathf.Max(0f, SisaWaktu - Time.deltaTime);
        AturBar(SisaWaktu / durasiDetik);

        // 10 detik terakhir: bar berkedip merah dan berbunyi tiap detik.
        if (SisaWaktu > 0f && SisaWaktu <= 10f)
        {
            if (Mathf.Ceil(sebelum) != Mathf.Ceil(SisaWaktu)) Suara.Detik();
            if (isiBarWaktu)
            {
                if (!warnaDisimpan) { warnaAwal = isiBarWaktu.color; warnaDisimpan = true; }
                float denyut = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
                isiBarWaktu.color = Color.Lerp(warnaAwal, new Color(1f, 0.25f, 0.2f, warnaAwal.a), denyut);
            }
        }
        else if (warnaDisimpan && isiBarWaktu && SisaWaktu > 10f)
        {
            isiBarWaktu.color = warnaAwal;   // waktu ditambah lagi: kembali normal
        }

        if (SisaWaktu <= 0f)
        {
            if (isiBarWaktu && warnaDisimpan) isiBarWaktu.color = warnaAwal;
            Suara.Habis();
            berjalan = false;
            Debug.Log("Waktu habis");
            SaatWaktuHabis?.Invoke();
        }
    }

    void AturBar(float porsi)
    {
        if (!isiBarWaktu) return;

        isiBarWaktu.transform.localScale =
            new Vector3(skalaAwal.x * porsi, skalaAwal.y, skalaAwal.z);
    }

    // Mengubah lama level (dipanggil HasilLevel). Bar ikut menyesuaikan di frame berikutnya.
    public void AturDurasi(float detik)
    {
        durasiDetik = Mathf.Max(1f, detik);
        SisaWaktu = durasiDetik;
    }

    public void Mulai() { berjalan = true; }
    public void Jeda() { berjalan = false; }

    public void TambahWaktu(float detik)
    {
        SisaWaktu = Mathf.Min(durasiDetik, SisaWaktu + detik);
        AturBar(SisaWaktu / durasiDetik);
    }
}