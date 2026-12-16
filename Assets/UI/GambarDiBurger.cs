using UnityEngine;

// Dipasang di bahan yang gambarnya di nampan berbeda dengan gambarnya di burger.
// Contoh: ASET_SAUS tampil sebagai botol saus di nampan, tapi sebagai kelokan saus di burger dan kertas pesanan.
public class GambarDiBurger : MonoBehaviour
{
    [Tooltip("Gambar bahan ini saat berada di burger dan di kertas pesanan")]
    public Sprite gambar;
    [Tooltip("Ukuran ikon di kertas pesanan (bahan lain memakai 0,3)")]
    public float skalaIkonPesanan = 0.3f;
    [Tooltip("Pengali ukuran di burger. Dipakai kalau gambarnya punya bagian tambahan, misalnya kertas alas.")]
    public float pengaliUkuran = 1f;
    [Tooltip("Centang kalau gambar ini hanya untuk burger; kertas pesanan dan tinggi tumpukan memakai gambar di nampan.")]
    public bool hanyaDiBurger = false;
}
