using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Perpindahan layar: logo burger terbelah menutup dari atas dan bawah, scene dimuat di baliknya,
// lalu terbuka lagi. Dipakai saat kartu hari ditekan di layar pilih level.
public class TransisiBurger : MonoBehaviour
{
    // true selama layar masih tertutup atau sedang membuka; panel sebelum main menunggu ini selesai.
    public static bool Menutupi { get; private set; }

    const float LamaTutup = 0.55f;
    const float LamaPantul = 0.22f;
    const float LamaTahan = 0.45f;
    const float LamaBuka = 0.5f;
    const float JarakAtas = 820f;
    const float JarakBawah = 640f;

    RectTransform atas, bawah;

    public static void Pindah(string namaScene)
    {
        if (Menutupi) return;

        Texture2D gambarAtas = Resources.Load<Texture2D>("Transisi/Burger_Atas");
        Texture2D gambarBawah = Resources.Load<Texture2D>("Transisi/Burger_Bawah");
        if (gambarAtas == null || gambarBawah == null)
        {
            SceneManager.LoadScene(namaScene);
            return;
        }

        GameObject go = new GameObject("Transisi_Burger", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(go);
        Canvas kanvas = go.GetComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 1000;
        CanvasScaler skala = go.GetComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        Menutupi = true;
        go.AddComponent<TransisiBurger>().Mulai(namaScene, gambarAtas, gambarBawah);
    }

    // Kalau Play dihentikan di tengah animasi, jangan sampai tandanya tertinggal.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Bersihkan() { Menutupi = false; }

    void Mulai(string namaScene, Texture2D gambarAtas, Texture2D gambarBawah)
    {
        // lapisan bening supaya tombol di belakang tidak bisa ditekan selama animasi
        Image penghalang = Buat("Penghalang", null, 4000f, 3000f);
        penghalang.color = Color.clear;

        atas = Buat("Burger_Atas", gambarAtas, 2240f, 1300f).rectTransform;
        bawah = Buat("Burger_Bawah", gambarBawah, 2240f, 1300f).rectTransform;
        Atur(JarakAtas, -JarakBawah);

        StartCoroutine(Jalan(namaScene));
    }

    IEnumerator Jalan(string namaScene)
    {
        // menutup
        for (float t = 0f; t < LamaTutup; t += Langkah())
        {
            float k = Halus(t / LamaTutup);
            Atur(JarakAtas * (1f - k), -JarakBawah * (1f - k));
            yield return null;
        }
        // membal sedikit saat bertemu
        for (float t = 0f; t < LamaPantul; t += Langkah())
        {
            float p = Mathf.Sin(t / LamaPantul * Mathf.PI) * 28f;
            Atur(p, -p);
            yield return null;
        }
        Atur(0f, 0f);

        SceneManager.LoadScene(namaScene);
        for (float t = 0f; t < LamaTahan; t += Langkah()) yield return null;

        // membuka
        for (float t = 0f; t < LamaBuka; t += Langkah())
        {
            float k = Halus(t / LamaBuka);
            Atur(JarakAtas * k, -JarakBawah * k);
            yield return null;
        }

        Menutupi = false;
        Destroy(gameObject);
    }

    // Waktu asli (permainan sedang dihentikan); frame tersendat saat memuat tidak membuat lompat.
    static float Langkah() { return Mathf.Min(Time.unscaledDeltaTime, 0.033f); }

    static float Halus(float x) { return x * x * (3f - 2f * x); }

    void Atur(float geserAtas, float geserBawah)
    {
        atas.anchoredPosition = new Vector2(0f, geserAtas);
        bawah.anchoredPosition = new Vector2(0f, geserBawah);
    }

    Image Buat(string nama, Texture2D tex, float lebar, float tinggi)
    {
        RectTransform rt = (RectTransform)new GameObject(nama, typeof(RectTransform)).transform;
        rt.SetParent(transform, false);
        rt.sizeDelta = new Vector2(lebar, tinggi);
        Image img = rt.gameObject.AddComponent<Image>();
        if (tex != null) img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return img;
    }
}
