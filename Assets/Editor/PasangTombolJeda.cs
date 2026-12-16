using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menaruh gambar tombol jeda di scene sebagai penanda letak, supaya bisa digeser dan diubah ukurannya
// dengan mouse di Scene view. Saat Play, tombol jeda yang asli muncul tepat di situ.
public static class PasangTombolJeda
{
    [MenuItem("Tools/Pasang Tombol Jeda di Scene")]
    static void Pasang()
    {
        Camera kamera = Camera.main;
        if (kamera == null)
        {
            EditorUtility.DisplayDialog("Tombol jeda", "Kamera utama (Main Camera) tidak ditemukan. Buka scene BURGER 3 dulu.", "OK");
            return;
        }

        GameObject lama = GameObject.Find("Tombol_Jeda_Letak");
        if (lama != null)
        {
            Selection.activeGameObject = lama;
            SceneView.lastActiveSceneView?.FrameSelected();
            Debug.Log("Tombol jeda sudah ada di scene (Tombol_Jeda_Letak). Geser dengan mouse lalu simpan scene (Ctrl+S).");
            return;
        }

        Sprite gambar = Resources.Load<Sprite>("Jeda/Tombol_Jeda");
        if (gambar == null)
        {
            EditorUtility.DisplayDialog("Tombol jeda", "Gambar Assets/Resources/Jeda/Tombol_Jeda.png tidak ditemukan.", "OK");
            return;
        }

        // Letak awal: kiri bawah, di sebelah kiri roti (layar 1920x1080).
        float satuan = 1080f / (2f * kamera.orthographicSize);
        Vector3 pusat = kamera.transform.position;
        Vector3 posisi = new Vector3(pusat.x + (62f - 960f) / satuan, pusat.y + (540f - 962f) / satuan, 0f);

        GameObject go = new GameObject("Tombol_Jeda_Letak");
        Undo.RegisterCreatedObjectUndo(go, "Pasang tombol jeda");
        go.transform.position = posisi;
        float skala = 82f / satuan / gambar.bounds.size.x;
        go.transform.localScale = new Vector3(skala, skala, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = gambar;
        sr.sortingOrder = 500;

        EditorSceneManager.MarkSceneDirty(go.scene);
        EditorSceneManager.SaveScene(go.scene);
        Selection.activeGameObject = go;
        SceneView.lastActiveSceneView?.FrameSelected();
        Debug.Log("Tombol jeda terpasang (Tombol_Jeda_Letak). Geser atau ubah ukurannya di Scene view, lalu simpan scene (Ctrl+S).");
    }
}
