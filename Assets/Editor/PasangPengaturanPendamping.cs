using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Membuat objek PENGATURAN_PENDAMPING di scene: dua titik yang bisa digeser di Scene view
// dan daftar ukuran pendamping, supaya letak dan ukuran bisa diatur tanpa Play.
public static class PasangPengaturanPendamping
{
    [MenuItem("Tools/Pasang Pengaturan Pendamping")]
    static void Pasang()
    {
        if (Object.FindFirstObjectByType<PengaturanPendamping>() != null)
        {
            EditorUtility.DisplayDialog("Pendamping", "PENGATURAN_PENDAMPING sudah ada di scene. Pilih objeknya di Hierarchy untuk mengatur.", "OK");
            Selection.activeGameObject = Object.FindFirstObjectByType<PengaturanPendamping>().gameObject;
            return;
        }

        GameObject spawn = GameObject.Find("SpawnPoint");
        Vector3 dasar = spawn != null ? spawn.transform.position : new Vector3(-6.6f, -0.71f, 0f);
        Camera kamera = Camera.main;
        Vector3 kertas = new Vector3(5.78f + 1.5f, 0.4f + 1.0f, 0f);
        if (kamera != null)
        {
            kertas = kamera.ViewportToWorldPoint(new Vector3(0.825f, 0.46f, 0f)) + new Vector3(1.5f, 1.0f, 0f);
            kertas.z = 0f;
        }

        GameObject akar = new GameObject("PENGATURAN_PENDAMPING");
        Undo.RegisterCreatedObjectUndo(akar, "Pengaturan pendamping");
        PengaturanPendamping p = akar.AddComponent<PengaturanPendamping>();

        GameObject nampan = new GameObject("Titik_Nampan");
        nampan.transform.SetParent(akar.transform, false);
        nampan.transform.position = new Vector3(dasar.x + 2.1f, dasar.y - 0.25f, 0f);
        GameObject pesanan = new GameObject("Titik_Pesanan");
        pesanan.transform.SetParent(akar.transform, false);
        pesanan.transform.position = kertas;
        p.titikNampan = nampan.transform;
        p.titikPesanan = pesanan.transform;

        foreach (string nama in new[] { "SAMPING_KENTANG", "SAMPING_KOLA", "SAMPING_STROBERI" })
            p.ukuran.Add(new PengaturanPendamping.UkuranPendamping { nama = nama, ukuran = 0.5f });

        EditorSceneManager.MarkSceneDirty(akar.scene);
        EditorSceneManager.SaveScene(akar.scene);
        Selection.activeGameObject = akar;
        Debug.Log("PENGATURAN_PENDAMPING terpasang. Geser Titik_Nampan dan Titik_Pesanan di Scene view, ubah Ukuran di Inspector, lalu simpan scene.");
    }
}
