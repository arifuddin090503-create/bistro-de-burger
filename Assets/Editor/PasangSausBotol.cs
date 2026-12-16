using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Mengubah ASET_SAUS di nampan menjadi botol saus. Di burger dan kertas pesanan tetap tampil kelokan saus.
public static class PasangSausBotol
{
    [MenuItem("Tools/Jadikan Saus di Nampan Botol")]
    static void Pasang()
    {
        GameObject saus = GameObject.Find("ASET_SAUS");
        if (saus == null)
        {
            EditorUtility.DisplayDialog("Saus", "ASET_SAUS tidak ditemukan. Jalankan Tools > Pasang Bahan Baru dulu, atau buka scene BURGER 3.", "OK");
            return;
        }

        Sprite kelok = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/BAHAN MAKAN/ASET_SAUS.png");
        Sprite botol = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/BAHAN MAKAN/Botol_Saus.png");
        if (kelok == null || botol == null)
        {
            EditorUtility.DisplayDialog("Saus", "Gambar saus atau botol belum terbaca sebagai sprite. Tunggu Unity selesai mengimpor lalu coba lagi.", "OK");
            return;
        }

        SpriteRenderer sr = saus.GetComponent<SpriteRenderer>();
        Undo.RecordObject(sr, "Botol saus");
        sr.sprite = botol;

        // Botol berukuran lain dari gambar bahan, jadi skalanya disetel ulang (posisi tetap).
        Undo.RecordObject(saus.transform, "Botol saus");
        saus.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

        GambarDiBurger g = saus.GetComponent<GambarDiBurger>();
        if (g == null) g = Undo.AddComponent<GambarDiBurger>(saus);
        Undo.RecordObject(g, "Botol saus");
        g.gambar = kelok;
        g.skalaIkonPesanan = 0.3f;

        // Kotak klik mengikuti botol.
        BoxCollider2D kotak = saus.GetComponent<BoxCollider2D>();
        if (kotak != null) Object.DestroyImmediate(kotak);
        saus.AddComponent<BoxCollider2D>();

        EditorSceneManager.MarkSceneDirty(saus.scene);
        EditorSceneManager.SaveScene(saus.scene);
        Debug.Log("Saus di nampan sekarang botol; di burger tetap kelokan saus.");
    }
}
