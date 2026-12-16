using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Memasang es krim dan sosis sebagai pendamping di dua kolom kosong nampan bahan.
public static class PasangSosisEsKrim
{
    [MenuItem("Tools/Pasang Es Krim dan Sosis")]
    static void Pasang()
    {
        GameObject acuan = GameObject.Find("SAMPING_KOLA");
        if (acuan == null)
        {
            EditorUtility.DisplayDialog("Pendamping", "SAMPING_KOLA tidak ditemukan. Buka scene BURGER 3 dulu.", "OK");
            return;
        }

        // Kolom kosong berada di antara kentang/cabai dan minuman.
        float x = 5.45f;
        float yAtas = acuan.transform.position.y;
        GameObject stroberi = GameObject.Find("SAMPING_STROBERI");
        float yBawah = stroberi != null ? stroberi.transform.position.y : yAtas - 1.08f;

        int dibuat = 0;
        dibuat += Buat(acuan, "SAMPING_ESKRIM", "Assets/BAHAN MAKAN/Es_Krim.png", new Vector3(x, yAtas, 0f), 0.6f);
        dibuat += Buat(acuan, "SAMPING_SOSIS", "Assets/BAHAN MAKAN/Sosis.png", new Vector3(x, yBawah, 0f), 0.62f);

        PengaturanPendamping atur = Object.FindFirstObjectByType<PengaturanPendamping>();
        if (atur != null)
        {
            Undo.RecordObject(atur, "Ukuran pendamping");
            Tambah(atur, "SAMPING_ESKRIM", 0.65f);
            Tambah(atur, "SAMPING_SOSIS", 0.65f);
            EditorUtility.SetDirty(atur);
        }

        EditorSceneManager.MarkSceneDirty(acuan.scene);
        EditorSceneManager.SaveScene(acuan.scene);
        Debug.Log("Es krim dan sosis terpasang: " + dibuat + " objek ditambahkan.");
    }

    static void Tambah(PengaturanPendamping atur, string nama, float ukuran)
    {
        foreach (var u in atur.ukuran) if (u != null && u.nama == nama) return;
        atur.ukuran.Add(new PengaturanPendamping.UkuranPendamping { nama = nama, ukuran = ukuran });
    }

    static int Buat(GameObject acuan, string nama, string jalurGambar, Vector3 posisi, float skala)
    {
        if (GameObject.Find(nama) != null) return 0;

        Sprite gambar = AssetDatabase.LoadAssetAtPath<Sprite>(jalurGambar);
        if (gambar == null)
        {
            Debug.LogWarning("Gambar " + jalurGambar + " belum terbaca sebagai sprite. Tunggu Unity selesai mengimpor lalu coba lagi.");
            return 0;
        }

        GameObject baru = Object.Instantiate(acuan, acuan.transform.parent);
        Undo.RegisterCreatedObjectUndo(baru, "Pendamping baru");
        baru.name = nama;
        baru.transform.position = posisi;
        baru.transform.localScale = new Vector3(skala, skala, 1f);
        baru.GetComponent<SpriteRenderer>().sprite = gambar;

        BoxCollider2D kotak = baru.GetComponent<BoxCollider2D>();
        if (kotak != null) Object.DestroyImmediate(kotak);
        baru.AddComponent<BoxCollider2D>();
        return 1;
    }
}
