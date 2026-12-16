using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Memasang font Lilita One (krem dengan garis cokelat) di tulisan dekat bendera pada scene permainan.
public static class RapikanTeksGame
{
    [MenuItem("Tools/Pakai Font Lilita di Teks Bendera")]
    static void PasangFontBendera()
    {
        TMP_FontAsset font = BuatLayarPilihLevel.BuatFontAsset();
        if (font == null)
        {
            Debug.LogError("RapikanTeksGame: font Lilita One tidak ditemukan. Jalankan Tools > Buat Layar Pilih Level dulu.");
            return;
        }

        Material gaya = BuatLayarPilihLevel.BuatGaya(font, "Krem Garis", BuatLayarPilihLevel.Krem, true);   // krem karena kotak bendera gelap

        TMP_Text[] semua = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int jumlah = 0;
        foreach (TMP_Text t in semua)
        {
            if (t.gameObject.name != "Teks_Target") continue;

            Undo.RecordObject(t, "Font teks bendera");
            t.font = font;
            if (gaya != null) t.fontSharedMaterial = gaya;
            t.enableAutoSizing = true;
            t.fontSizeMin = 12;
            t.fontSizeMax = 26;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.alignment = TextAlignmentOptions.Center;
            EditorUtility.SetDirty(t);
            jumlah++;
        }

        if (jumlah == 0)
        {
            Debug.LogWarning("RapikanTeksGame: objek Teks_Target tidak ada di scene yang terbuka. Buka scene BURGER 3 dulu.");
            return;
        }

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("RapikanTeksGame: font Lilita terpasang di " + jumlah + " teks bendera.");
    }
}
