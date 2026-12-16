using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Pengaturan letak dan ukuran pendamping (kentang, kola, stroberi), bisa diubah di Scene view tanpa Play.
//  - Titik_Nampan  : tempat pendamping diletakkan di nampan setelah diklik. Geser titiknya di Scene view.
//  - Titik_Pesanan : tempat pendamping di kolom kanan kertas pesanan. Geser titiknya di Scene view.
//  - Ukuran        : besar masing-masing pendamping (angka di Inspector).
// Kotak berwarna di Scene view menunjukkan perkiraan ukuran dan letaknya.
// Dipasang lewat Tools > Pasang Pengaturan Pendamping.
public class PengaturanPendamping : MonoBehaviour
{
    [System.Serializable]
    public class UkuranPendamping
    {
        public string nama;
        [Tooltip("Ukuran di nampan setelah diklik. 0,5 = sedang.")]
        public float ukuran = 0.5f;
        [Tooltip("Kemiringan di nampan (derajat). 0 = tegak.")]
        public float miring = 0f;
    }

    public bool CariMiring(string namaItem, out float hasil)
    {
        foreach (UkuranPendamping u in ukuran)
        {
            if (u != null && u.nama == namaItem) { hasil = u.miring; return true; }
        }
        hasil = 0f;
        return false;
    }

    public Transform titikNampan;
    public Transform titikPesanan;
    public List<UkuranPendamping> ukuran = new List<UkuranPendamping>();
    [Tooltip("Ukuran ikon pendamping di kertas pesanan (1 = sama dengan ikon di nampan)")]
    public float ukuranDiPesanan = 0.9f;

    // Lebar burger di meja (sama dengan Lebar Burger di BurgerManager), dipakai untuk perkiraan kotak di Scene view.
    public float lebarBurgerPerkiraan = 2.7f;

    public bool CariUkuran(string namaItem, out float hasil)
    {
        foreach (UkuranPendamping u in ukuran)
        {
            if (u != null && u.nama == namaItem) { hasil = u.ukuran; return true; }
        }
        hasil = 1f;
        return false;
    }

#if UNITY_EDITOR
    static readonly Color[] Warna = { new Color(1f, 0.8f, 0.2f, 0.9f), new Color(0.9f, 0.3f, 0.2f, 0.9f), new Color(1f, 0.5f, 0.7f, 0.9f) };

    void OnDrawGizmos()
    {
        if (titikNampan != null)
        {
            for (int i = 0; i < ukuran.Count; i++)
            {
                Gizmos.color = Warna[i % Warna.Length];
                float sisi = lebarBurgerPerkiraan * ukuran[i].ukuran;
                Gizmos.DrawWireCube(titikNampan.position + Vector3.up * sisi * 0.5f, new Vector3(sisi, sisi, 0f));
            }
            Handles.Label(titikNampan.position + Vector3.down * 0.15f, "Pendamping di nampan");
            Gizmos.color = Color.white;
            Gizmos.DrawSphere(titikNampan.position, 0.06f);
        }

        if (titikPesanan != null)
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.9f);
            float sisi = 1.0f * ukuranDiPesanan;
            Gizmos.DrawWireCube(titikPesanan.position, new Vector3(sisi, sisi, 0f));
            Handles.Label(titikPesanan.position + Vector3.down * (sisi * 0.5f + 0.1f), "Pendamping di kertas pesanan");
        }
    }
#endif
}
