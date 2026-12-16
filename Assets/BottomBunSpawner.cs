using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider2D))]
public class BottomBunSpawner : MonoBehaviour
{
    [Header("Opsional (boleh kosong)")]
    [SerializeField] private GameObject bunPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Vector2 bunScale = new Vector2(0.357f, 0.3357f);

    [Header("Animasi pop (roti di meja)")]
    [SerializeField] private float popDuration = 0.25f;
    [SerializeField] private float popOvershoot = 1.15f;

    [Header("Animasi tekan (roti di nampan)")]
    [SerializeField] private float pressDuration = 0.15f;
    [SerializeField] private float pressScale = 0.85f;

    private GameObject currentBun;
    private Collider2D slotCollider;
    private Camera cam;
    private Vector3 slotScale;
    private Coroutine pressRoutine;

    private void Awake()
    {
        slotCollider = GetComponent<Collider2D>();
        cam = Camera.main;
        slotScale = transform.localScale;
        if (spawnPoint == null)
        {
            GameObject found = GameObject.Find("SpawnPoint");
            if (found != null) spawnPoint = found.transform;
        }
    }

    private void Update()
    {
        if (!ClickedThisFrame(out Vector2 screenPos)) return;
        Vector2 worldPos = cam.ScreenToWorldPoint(screenPos);
        if (slotCollider.OverlapPoint(worldPos))
        {
            if (pressRoutine != null) StopCoroutine(pressRoutine);
            pressRoutine = StartCoroutine(PressSlot());
            SpawnBun();
        }
    }

    private bool ClickedThisFrame(out Vector2 screenPos)
    {
        if (PanelHari.Terbuka || MenuJeda.Terbuka) { screenPos = default; return false; }
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        { screenPos = mouse.position.ReadValue(); return true; }
        var touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
        { screenPos = touch.primaryTouch.position.ReadValue(); return true; }
#else
        if (Input.GetMouseButtonDown(0))
        { screenPos = Input.mousePosition; return true; }
#endif
        screenPos = default;
        return false;
    }

    public void SpawnBun()
    {
        if (currentBun != null || spawnPoint == null) return;

        if (bunPrefab != null)
        {
            currentBun = Instantiate(bunPrefab, spawnPoint.position, Quaternion.identity);
        }
        else
        {
            SpriteRenderer slotRenderer = GetComponent<SpriteRenderer>();
            currentBun = new GameObject("RotiBawah");
            currentBun.transform.position = spawnPoint.position;
            currentBun.transform.localScale = new Vector3(bunScale.x, bunScale.y, 1f);
            SpriteRenderer sr = currentBun.AddComponent<SpriteRenderer>();
            sr.sprite = slotRenderer.sprite;
            sr.sharedMaterial = slotRenderer.sharedMaterial;
            sr.sortingLayerID = slotRenderer.sortingLayerID;
            sr.sortingOrder = slotRenderer.sortingOrder + 1;
        }

        StartCoroutine(PopIn(currentBun.transform));
    }

    // Roti di nampan mengecil sebentar lalu kembali, seperti tombol ditekan.
    private IEnumerator PressSlot()
    {
        Vector3 small = slotScale * pressScale;
        float half = pressDuration * 0.5f;

        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(slotScale, small, t / half);
            yield return null;
        }
        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(small, slotScale, t / half);
            yield return null;
        }
        transform.localScale = slotScale;
    }

    // Roti di meja muncul dari kecil, sedikit kebesaran, lalu ukuran normal.
    private IEnumerator PopIn(Transform target)
    {
        Vector3 finalScale = target.localScale;
        Vector3 bigScale = finalScale * popOvershoot;
        float half = popDuration * 0.6f;

        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            if (target == null) yield break;
            target.localScale = Vector3.Lerp(Vector3.zero, bigScale, t / half);
            yield return null;
        }
        for (float t = 0f; t < popDuration - half; t += Time.deltaTime)
        {
            if (target == null) yield break;
            target.localScale = Vector3.Lerp(bigScale, finalScale, t / (popDuration - half));
            yield return null;
        }
        if (target != null) target.localScale = finalScale;
    }

    public void ClearBun()
    {
        if (currentBun != null) Destroy(currentBun);
        currentBun = null;
    }
}
