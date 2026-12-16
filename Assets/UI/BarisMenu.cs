using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Memberi tahu Lobi saat kursor berada di atas satu baris menu.
public class BarisMenu : MonoBehaviour, IPointerEnterHandler
{
    public Action saatDisorot;
    public void OnPointerEnter(PointerEventData eventData) { if (saatDisorot != null) saatDisorot(); }
}
