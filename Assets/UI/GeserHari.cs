using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Deretan kartu hari yang bisa digeser: diseret dengan mouse/jari, roda mouse, atau tombol panah.
public class GeserHari : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    public RectTransform isi;          // induk semua kartu
    public float lebar = 1380f;        // jarak antara dua kelompok kartu
    public int jumlah = 2;
    public Action<int> saatPindah;

    public int Posisi { get; private set; }

    Vector2 awal;
    float laju;
    bool diseret;

    public void Siapkan(RectTransform isiKartu, float jarak, int banyak, int posisiAwal)
    {
        isi = isiKartu;
        lebar = jarak;
        jumlah = banyak;
        awal = isi.anchoredPosition;
        Pindah(posisiAwal);
        isi.anchoredPosition = Tujuan();   // langsung di tempatnya, tanpa meluncur
    }

    public void Pindah(int posisi)
    {
        Posisi = Mathf.Clamp(posisi, 0, jumlah - 1);
        if (saatPindah != null) saatPindah(Posisi);
    }

    Vector2 Tujuan() { return awal + new Vector2(-lebar * Posisi, 0f); }

    public void OnBeginDrag(PointerEventData e) { diseret = true; laju = 0f; }

    public void OnDrag(PointerEventData e)
    {
        float x = isi.anchoredPosition.x + e.delta.x / SkalaKanvas();
        // sedikit bisa ditarik melewati ujung, lalu kembali sendiri
        x = Mathf.Clamp(x, awal.x - lebar * (jumlah - 1) - 120f, awal.x + 120f);
        isi.anchoredPosition = new Vector2(x, awal.y);
    }

    public void OnEndDrag(PointerEventData e)
    {
        diseret = false;
        float seretan = (e.position.x - e.pressPosition.x) / SkalaKanvas();
        if (seretan < -120f) Pindah(Posisi + 1);
        else if (seretan > 120f) Pindah(Posisi - 1);
    }

    public void OnScroll(PointerEventData e)
    {
        float putar = Mathf.Abs(e.scrollDelta.x) > Mathf.Abs(e.scrollDelta.y) ? -e.scrollDelta.x : e.scrollDelta.y;
        if (putar < 0f) Pindah(Posisi + 1);
        else if (putar > 0f) Pindah(Posisi - 1);
    }

    float SkalaKanvas()
    {
        Canvas kanvas = GetComponentInParent<Canvas>();
        return kanvas != null && kanvas.scaleFactor > 0f ? kanvas.scaleFactor : 1f;
    }

    void Update()
    {
        if (diseret || isi == null) return;
        float x = Mathf.SmoothDamp(isi.anchoredPosition.x, Tujuan().x, ref laju, 0.16f,
                                   Mathf.Infinity, Mathf.Min(Time.unscaledDeltaTime, 0.033f));
        isi.anchoredPosition = new Vector2(x, awal.y);
    }
}
