using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menaruh kotak hijau "Tanda_Letak" di scene sebagai penanda letak centang dan silang pesanan.
// Geser dan ubah ukurannya dengan mouse di Scene view; saat Play kotaknya hilang dan tandanya muncul tepat di situ.
[InitializeOnLoad]
public static class PasangTandaLetak
{
    static PasangTandaLetak()
    {
        EditorApplication.delayCall += OtomatisSaatSceneGameTerbuka;
    }

    static void OtomatisSaatSceneGameTerbuka()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (GameObject.Find("Kertas_Pesanan") == null) return;   // hanya di scene permainan
        if (GameObject.Find("Tanda_Letak") != null) return;
        Buat(false);
    }

    [MenuItem("Tools/Pasang Kotak Tanda Pesanan di Scene")]
    static void DariMenu() { Buat(true); }

    static void Buat(bool pilih)
    {
        GameObject lama = GameObject.Find("Tanda_Letak");
        if (lama != null)
        {
            if (pilih) { Selection.activeGameObject = lama; SceneView.lastActiveSceneView?.FrameSelected(); }
            return;
        }
        GameObject kertas = GameObject.Find("Kertas_Pesanan");
        if (kertas == null)
        {
            if (pilih) EditorUtility.DisplayDialog("Tanda pesanan", "Objek Kertas_Pesanan tidak ditemukan. Buka scene BURGER 3 dulu.", "OK");
            return;
        }

        Sprite gambar = Resources.Load<Sprite>("Jeda/Kotak_Tanda");
        if (gambar == null)
        {
            string jalur = "Assets/Resources/Jeda/Kotak_Tanda.png";
            TextureImporter imp = AssetImporter.GetAtPath(jalur) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            gambar = Resources.Load<Sprite>("Jeda/Kotak_Tanda");
        }
        if (gambar == null) return;

        SpriteRenderer kr = kertas.GetComponent<SpriteRenderer>();
        Vector3 pusat = kr != null ? kr.bounds.center : kertas.transform.position;
        float lebar = kr != null ? 0.5f * Mathf.Min(kr.bounds.size.x, kr.bounds.size.y) : 2f;

        GameObject go = new GameObject("Tanda_Letak");
        Undo.RegisterCreatedObjectUndo(go, "Pasang kotak tanda pesanan");
        go.transform.position = new Vector3(pusat.x, pusat.y, 0f);
        float skala = lebar / gambar.bounds.size.x;
        go.transform.localScale = new Vector3(skala, skala, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = gambar;
        sr.sortingOrder = 500;
        EditorSceneManager.MarkSceneDirty(go.scene);
        if (pilih)
        {
            Selection.activeGameObject = go;
            SceneView.lastActiveSceneView?.FrameSelected();
        }
        Debug.Log("Kotak Tanda_Letak terpasang di kertas pesanan. Geser dan ubah ukurannya di Scene view, lalu simpan scene (Ctrl+S).");
    }
}
