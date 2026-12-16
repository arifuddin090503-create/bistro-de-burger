using UnityEngine;
using UnityEngine.EventSystems;

// Papan tulis bergoyang sebentar saat ditunjuk atau diklik.
public class GoyangPapan : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public RectTransform papan;
    public float sudut = 3.5f;
    public float lama = 0.6f;
    float mulai = -10f;

    public void OnPointerEnter(PointerEventData eventData) { Goyang(); }
    public void OnPointerClick(PointerEventData eventData) { Goyang(); }

    void Goyang()
    {
        if (Time.unscaledTime - mulai > lama) mulai = Time.unscaledTime;
    }

    void Update()
    {
        if (papan == null) return;
        float t = (Time.unscaledTime - mulai) / lama;
        float z = t < 1f ? Mathf.Sin(t * Mathf.PI * 4f) * sudut * (1f - t) : 0f;
        papan.localRotation = Quaternion.Euler(0f, 0f, z);
    }
}
