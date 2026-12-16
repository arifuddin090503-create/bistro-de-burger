using UnityEngine;
using UnityEngine.EventSystems;

// Mencatat apakah mouse sedang di atas tombol dan apakah sedang ditekan (dipakai animasi panel).
public class SentuhTombol : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public bool Disentuh { get; private set; }
    public bool Ditekan { get; private set; }

    public void OnPointerEnter(PointerEventData e) { Disentuh = true; Suara.Sentuh(); }
    public void OnPointerExit(PointerEventData e) { Disentuh = false; Ditekan = false; }
    public void OnPointerDown(PointerEventData e) { Ditekan = true; Suara.Klik(); }
    public void OnPointerUp(PointerEventData e) { Ditekan = false; }
}
