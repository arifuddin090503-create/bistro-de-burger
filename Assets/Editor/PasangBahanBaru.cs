using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menambah bahan burger baru (saus kelok dan cabai) ke nampan di scene yang terbuka.
// Bahan dibuat dengan menyalin ASET_TOMAT supaya semua pengaturannya sama dengan bahan lain.
// Karena namanya diawali "ASET_", BurgerManager otomatis memakainya sebagai bahan pesanan.
public static class PasangBahanBaru
{
    [MenuItem("Tools/Pasang Bahan Baru (Saus, Cabai, Pendamping)")]
    static void Pasang()
    {
        GameObject acuan = GameObject.Find("ASET_TOMAT");
        if (acuan == null)
        {
            EditorUtility.DisplayDialog("Bahan baru", "ASET_TOMAT tidak ditemukan. Buka scene BURGER 3 dulu.", "OK");
            return;
        }

        int dibuat = 0;
        // Bahan burger (ditumpuk di burger)
        dibuat += Buat(acuan, "ASET_SAUS", "Assets/BAHAN MAKAN/ASET_SAUS.png", new Vector3(1.81f, -3.9f, 0f), 0f);
        dibuat += Buat(acuan, "ASET_CABAI", "Assets/BAHAN MAKAN/ASET_CABAI.png", new Vector3(3.62f, -2.85f, 0f), 0f);
        // Pendamping (tidak ditumpuk, langsung diletakkan di nampan)
        dibuat += Buat(acuan, "SAMPING_KENTANG", "Assets/BAHAN MAKAN/Kentang_Goreng.png", new Vector3(3.62f, -3.9f, 0f), 0.5f);
        dibuat += Buat(acuan, "SAMPING_KOLA", "Assets/BAHAN MAKAN/Kola.png", new Vector3(5.43f, -2.85f, 0f), 0.5f);
        dibuat += Buat(acuan, "SAMPING_STROBERI", "Assets/BAHAN MAKAN/Stroberi.png", new Vector3(5.43f, -3.9f, 0f), 0.5f);

        if (dibuat > 0)
        {
            EditorSceneManager.MarkSceneDirty(acuan.scene);
            EditorSceneManager.SaveScene(acuan.scene);
        }
        Debug.Log("Bahan baru terpasang: " + dibuat + " bahan ditambahkan.");
    }

    // skala > 0: ukuran di nampan; 0 = sama dengan ASET_TOMAT.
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
        Undo.RegisterCreatedObjectUndo(baru, "Bahan baru");
        baru.name = nama;
        baru.transform.position = posisi;
        baru.transform.localScale = skala > 0f ? new Vector3(skala, skala, 1f) : acuan.transform.localScale;

        SpriteRenderer sr = baru.GetComponent<SpriteRenderer>();
        sr.sprite = gambar;

        // Pengaturan kotak klik mengikuti gambar baru.
        BoxCollider2D kotak = baru.GetComponent<BoxCollider2D>();
        if (kotak != null) Object.DestroyImmediate(kotak);
        baru.AddComponent<BoxCollider2D>();
        return 1;
    }
}
