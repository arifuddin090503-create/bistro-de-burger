using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu Tools > Buat Pelanggan: menyusun karakter pelanggan dari gambar di Assets/Karakter
// dalam satu klik (lapisan, urutan depan-belakang, dan script ekspresi).
// Aman dijalankan berulang: lapisan lama di dalam objek "Pelanggan" diganti yang baru.
public static class BuatPelanggan
{
    const string Folder = "Assets/Karakter/";
    const string NamaLayer = "New Layer 1"; // di depan background, di belakang meja

    [MenuItem("Tools/Buat Pelanggan")]
    static void Buat()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Buat Pelanggan", "Tekan Stop dulu, lalu jalankan lagi.", "OK");
            return;
        }

        // Kumpulkan semua karakter: Karakter1_..., Karakter2_..., dan seterusnya.
        var daftar = new System.Collections.Generic.List<EkspresiPelanggan.DataKarakter>();
        for (int n = 1; n <= 20; n++)
        {
            string awalan = "Karakter" + n + "_";
            if (!System.IO.File.Exists(Folder + awalan + "Muka.png")) continue;

            var k = new EkspresiPelanggan.DataKarakter
            {
                nama = "Karakter" + n,
                leherTangan = Muat(awalan + "Leher dan Tanggan.png"),
                baju = Muat(awalan + "Baju.png"),
                muka = Muat(awalan + "Muka.png"),
                rambut = Muat(awalan + "Rambut.png"),
                senang = Muat(awalan + "Senang.png"),
                kesal = Muat(awalan + "Kesal.png"),
                marah = Muat(awalan + "Marah.png"),
            };
            if (k.muka == null || k.senang == null) continue;

            // Karakter dari satu gambar utuh (tanpa lapisan rambut): kepala bergerak menyatu dengan badan.
            k.kepalaMenyatu = k.rambut == null;

            // Titik tumpu gerakan dihitung dari gambarnya sendiri, jadi ukuran kanvas bebas.
            if (BatasGambar(awalan + "Muka.png", k.muka, out Rect bMuka))
            {
                k.titikLeher = new Vector2(bMuka.center.x, bMuka.yMin + bMuka.height * 0.06f);
                float dasar = bMuka.yMin;
                if (k.baju != null && BatasGambar(awalan + "Baju.png", k.baju, out Rect bBaju)) dasar = Mathf.Min(dasar, bBaju.yMin);
                if (k.leherTangan != null && BatasGambar(awalan + "Leher dan Tanggan.png", k.leherTangan, out Rect bBadan)) dasar = Mathf.Min(dasar, bBadan.yMin);
                k.titikKaki = new Vector2(bMuka.center.x, dasar);
            }
            daftar.Add(k);
        }

        if (daftar.Count == 0)
        {
            EditorUtility.DisplayDialog("Buat Pelanggan",
                "Tidak ada karakter yang ditemukan di folder Assets/Karakter. " +
                "Minimal harus ada Karakter1_Muka.png dan Karakter1_Senang.png.", "OK");
            return;
        }

        EkspresiPelanggan.DataKarakter pertama = daftar[0];
        Sprite badan = pertama.leherTangan, baju = pertama.baju, muka = pertama.muka, rambut = pertama.rambut;
        Sprite senang = pertama.senang, kesal = pertama.kesal, marah = pertama.marah;

        GameObject induk = GameObject.Find("Pelanggan");
        if (induk == null)
        {
            induk = new GameObject("Pelanggan");
            induk.transform.position = new Vector3(0f, 0.5f, 0f);
            Undo.RegisterCreatedObjectUndo(induk, "Buat Pelanggan");
        }

        for (int i = induk.transform.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(induk.transform.GetChild(i).gameObject);

        Lapisan(induk, "Leher dan Tangan", badan, 0);
        Lapisan(induk, "Baju", baju, 1);
        Lapisan(induk, "Muka", muka, 2);
        SpriteRenderer wajah = Lapisan(induk, "Ekspresi", senang, 3);
        Lapisan(induk, "Rambut", rambut, 4);

        EkspresiPelanggan eks = induk.GetComponent<EkspresiPelanggan>();
        if (eks == null) eks = Undo.AddComponent<EkspresiPelanggan>(induk);
        eks.wajah = wajah;
        eks.senang = senang;
        eks.kesal = kesal;
        eks.marah = marah;

        eks.titikLeher = pertama.titikLeher;
        eks.titikKaki = pertama.titikKaki;
        eks.daftarKarakter = daftar;
        EditorUtility.SetDirty(eks);

        EditorSceneManager.MarkSceneDirty(induk.scene);
        Selection.activeGameObject = induk;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();

        Debug.Log("Buat Pelanggan: " + daftar.Count + " karakter terpasang (" +
                  string.Join(", ", daftar.Select(d => d.nama)) + "). Geser objek Pelanggan kalau perlu, lalu Ctrl+S.");
    }

    static Sprite Muat(string namaFile)
    {
        // Mode Multiple memecah gambar jadi potongan terpisah (tiap mata, tiap tangan),
        // sehingga hanya satu potongan yang terpakai. Mode Single memakai gambar utuh.
        TextureImporter imp = AssetImporter.GetAtPath(Folder + namaFile) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite ||
                            imp.spriteImportMode != SpriteImportMode.Single))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.SaveAndReimport();
        }

        if (!System.IO.File.Exists(Folder + namaFile))
        {
            Debug.LogWarning("Buat Pelanggan: gambar tidak ada, lapisan ini dilewati: " + Folder + namaFile);
            return null;
        }

        Sprite s = AssetDatabase.LoadAllAssetsAtPath(Folder + namaFile).OfType<Sprite>().FirstOrDefault();
        if (s == null) Debug.LogWarning("Buat Pelanggan: gambar bukan Sprite: " + Folder + namaFile);
        return s;
    }

    // Mencari kotak terkecil yang memuat bagian tergambar (tidak transparan) dari sebuah gambar,
    // dalam satuan Unity dan diukur dari tengah kanvas, sama seperti posisi lapisan di karakter.
    static bool BatasGambar(string namaFile, Sprite sprite, out Rect batas)
    {
        batas = default;
        string path = Folder + namaFile;
        if (!System.IO.File.Exists(path)) return false;

        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(path))) return false;

            Color32[] px = tex.GetPixels32();
            int w = tex.width, h = tex.height;
            int xMin = w, xMax = -1, yMin = h, yMax = -1;
            for (int y = 0; y < h; y++)
            {
                int baris = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (px[baris + x].a < 20) continue;
                    if (x < xMin) xMin = x;
                    if (x > xMax) xMax = x;
                    if (y < yMin) yMin = y;
                    if (y > yMax) yMax = y;
                }
            }
            if (xMax < 0) return false;

            float ppu = sprite.pixelsPerUnit;
            batas = Rect.MinMaxRect((xMin - w / 2f) / ppu, (yMin - h / 2f) / ppu,
                                    (xMax + 1 - w / 2f) / ppu, (yMax + 1 - h / 2f) / ppu);
            return true;
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }
    }

    static SpriteRenderer Lapisan(GameObject induk, string nama, Sprite sprite, int urutan)
    {
        GameObject go = new GameObject(nama);
        Undo.RegisterCreatedObjectUndo(go, "Buat Pelanggan");
        go.transform.SetParent(induk.transform, false);
        go.transform.localPosition = EkspresiPelanggan.PosisiLapisan(sprite);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = NamaLayer;
        sr.sortingOrder = urutan;
        return sr;
    }
}
