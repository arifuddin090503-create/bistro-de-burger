using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu Tools > Buat Tabung Kesabaran: memasang tabung kesabaran pelanggan dalam satu klik
// dari gambar di Assets/UI (Tabung_Polos, Tabung_Hijau, Tabung_Kuning, Tabung_Merah).
// Aman dijalankan berulang: posisi dan ukuran objek "Tabung_Kesabaran" tidak diubah.
public static class BuatTabung
{
    const string Folder = "Assets/UI/";
    const string NamaLayer = "New Layer 1"; // di depan background, di belakang meja

    // Ukuran gambar Tabung_Polos dan tebal tepinya (piksel), untuk menaruh isi tepat di dalam kaca.
    const float LebarPolos = 97f, TinggiPolos = 411f;
    const float TepiKiri = 27f, TepiKanan = 27f, TepiAtas = 39f, TepiBawah = 43f;

    [MenuItem("Tools/Buat Tabung Kesabaran")]
    static void Buat()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Buat Tabung", "Tekan Stop dulu, lalu jalankan lagi.", "OK");
            return;
        }

        Sprite polos = Muat("Tabung_Polos.png");
        Sprite hijau = Muat("Tabung_Hijau.png");
        Sprite kuning = Muat("Tabung_Kuning.png");
        Sprite merah = Muat("Tabung_Merah.png");

        if (polos == null || hijau == null || kuning == null || merah == null)
        {
            EditorUtility.DisplayDialog("Buat Tabung",
                "Ada gambar tabung yang tidak ditemukan di folder Assets/UI. " +
                "Lihat tab Console untuk nama filenya.", "OK");
            return;
        }

        GameObject induk = GameObject.Find("Tabung_Kesabaran");
        if (induk == null)
        {
            induk = new GameObject("Tabung_Kesabaran");
            GameObject pelanggan = GameObject.Find("Pelanggan");
            induk.transform.position = pelanggan != null
                ? pelanggan.transform.position + new Vector3(-1.6f, 0f, 0f)
                : new Vector3(0f, 1f, 0f);
            induk.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            Undo.RegisterCreatedObjectUndo(induk, "Buat Tabung");
        }

        // Ingat layer yang sudah diatur sendiri, supaya tidak kembali ke awal saat menu dijalankan lagi.
        bool adaLayerLama = false;
        int layerLama = 0, urutanLama = 10;
        Transform bingkaiLama = induk.transform.Find("Bingkai");
        if (bingkaiLama != null && bingkaiLama.TryGetComponent(out SpriteRenderer srLama))
        {
            adaLayerLama = true;
            layerLama = srLama.sortingLayerID;
            urutanLama = srLama.sortingOrder;
        }

        for (int i = induk.transform.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(induk.transform.GetChild(i).gameObject);

        SpriteRenderer bingkai = Lapisan(induk, "Bingkai", polos, 10);
        bingkai.transform.localPosition = -polos.bounds.center;

        // Isi ditaruh tepat di bagian dalam kaca, di depan bingkai.
        float satuanX = polos.bounds.size.x / LebarPolos;
        float satuanY = polos.bounds.size.y / TinggiPolos;
        float lebarDalam = (LebarPolos - TepiKiri - TepiKanan) * satuanX;
        float tinggiDalam = (TinggiPolos - TepiAtas - TepiBawah) * satuanY;
        Vector3 skalaIsi = new Vector3(lebarDalam / hijau.bounds.size.x, tinggiDalam / hijau.bounds.size.y, 1f);
        Vector3 tengahDalam = new Vector3((TepiKiri - TepiKanan) / 2f * satuanX, (TepiBawah - TepiAtas) / 2f * satuanY, 0f);

        SpriteRenderer isi = Lapisan(induk, "Isi", hijau, 11);
        isi.transform.localScale = skalaIsi;
        isi.transform.localPosition = tengahDalam - Vector3.Scale(hijau.bounds.center, skalaIsi);

        if (adaLayerLama)
        {
            bingkai.sortingLayerID = layerLama;
            bingkai.sortingOrder = urutanLama;
            isi.sortingLayerID = layerLama;
            isi.sortingOrder = urutanLama + 1;
        }

        TabungKesabaran tabung = induk.GetComponent<TabungKesabaran>();
        if (tabung == null) tabung = Undo.AddComponent<TabungKesabaran>(induk);
        tabung.isi = isi;
        tabung.hijau = hijau;
        tabung.kuning = kuning;
        tabung.merah = merah;
        EditorUtility.SetDirty(tabung);

        EditorSceneManager.MarkSceneDirty(induk.scene);
        Selection.activeGameObject = induk;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();

        Debug.Log("Buat Tabung: tabung selesai dipasang. Geser objek Tabung_Kesabaran ke posisinya, lalu Ctrl+S.");
    }

    static Sprite Muat(string namaFile)
    {
        // Mode Single memakai gambar utuh sebagai satu sprite.
        TextureImporter imp = AssetImporter.GetAtPath(Folder + namaFile) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite ||
                            imp.spriteImportMode != SpriteImportMode.Single))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.SaveAndReimport();
        }

        Sprite s = AssetDatabase.LoadAllAssetsAtPath(Folder + namaFile).OfType<Sprite>().FirstOrDefault();
        if (s == null) Debug.LogWarning("Buat Tabung: gambar tidak ditemukan atau bukan Sprite: " + Folder + namaFile);
        return s;
    }

    static SpriteRenderer Lapisan(GameObject induk, string nama, Sprite sprite, int urutan)
    {
        GameObject go = new GameObject(nama);
        Undo.RegisterCreatedObjectUndo(go, "Buat Tabung");
        go.transform.SetParent(induk.transform, false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = NamaLayer;
        sr.sortingOrder = urutan;
        return sr;
    }
}
