using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Memasang strip atas (koin, waktu, bendera) langsung di scene yang terbuka,
// supaya semua bagiannya terlihat di Scene view dan bisa digeser dengan mouse.
public static class PasangStripAtas
{
    [MenuItem("Tools/Pasang Strip Atas di Scene")]
    static void Pasang()
    {
        Camera kamera = Camera.main;
        if (kamera == null)
        {
            EditorUtility.DisplayDialog("Strip atas", "Kamera utama (Main Camera) tidak ditemukan di scene ini. Buka scene BURGER 3 dulu.", "OK");
            return;
        }

        HudAtas lama = Object.FindFirstObjectByType<HudAtas>();
        if (lama != null)
        {
            if (!EditorUtility.DisplayDialog("Strip atas", "Strip atas sudah ada di scene. Pasang ulang? Posisi yang sudah kamu geser akan kembali ke susunan awal.", "Pasang ulang", "Batal"))
                return;
            Undo.DestroyObjectImmediate(lama.gameObject);
        }

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/LilitaOne SDF.asset");
        Material bahan = AssetDatabase.LoadAssetAtPath<Material>("Assets/Fonts/LilitaOne - Krem Garis.mat");

        GameObject akar = new GameObject("HUD_Atas");
        Undo.RegisterCreatedObjectUndo(akar, "Pasang strip atas");
        HudAtas h = akar.AddComponent<HudAtas>();
        if (!h.Bangun(kamera, font, bahan))
        {
            Object.DestroyImmediate(akar);
            EditorUtility.DisplayDialog("Strip atas", "Gambar strip tidak ditemukan di Assets/Resources/Hud dan Assets/Resources/Koin.", "OK");
            return;
        }

        // Tampilan lama disembunyikan supaya tidak menumpuk dengan strip baru.
        foreach (string nama in new[] { "Bar_Koin_0", "Bar_Level_Bingkai_0", "Bar_Waktu_Bingkai_0", "Bar_Waktu_Isi_0" })
        {
            GameObject g = GameObject.Find(nama);
            if (g == null) continue;
            SpriteRenderer r = g.GetComponent<SpriteRenderer>();
            if (r == null) continue;
            Undo.RecordObject(r, "Sembunyikan tampilan lama");
            r.enabled = false;
        }
        GameObject teksLama = GameObject.Find("Teks_Target");
        if (teksLama != null)
        {
            Undo.RecordObject(teksLama, "Sembunyikan tampilan lama");
            teksLama.SetActive(false);
        }

        EditorSceneManager.MarkSceneDirty(akar.scene);
        EditorSceneManager.SaveScene(akar.scene);
        Selection.activeGameObject = akar;
        SceneView.lastActiveSceneView?.FrameSelected();
        Debug.Log("Strip atas terpasang. Geser Grup_Koin, Grup_Waktu, Grup_Bendera di Scene view, lalu simpan scene (Ctrl+S).");
    }
}
