using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu Tools > Buat Layar Pilih Level: membuat scene "PilihLevel" lengkap dari gambar di
// Assets/UI/Level (kartu, bar, tombol, bintang), font Lilita One, dan script PilihLevel.
// Aman dijalankan berulang: scene dibuat ulang dari awal.
public static class BuatLayarPilihLevel
{
    const string FolderGambar = "Assets/UI/Level/";
    const string FileFont = "Assets/Fonts/LilitaOne-Regular.ttf";
    const string FileFontAsset = "Assets/Fonts/LilitaOne SDF.asset";
    const string FileScene = "Assets/Scenes/PilihLevel.unity";
    const string FileSceneGame = "Assets/BURGER 3.unity";
    const string NamaSceneGame = "BURGER 3";
    const string Karakter = "0123456789 /+-.,:!?%()ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    internal static readonly Color Krem = new Color32(0xFC, 0xF5, 0xE5, 255);
    internal static readonly Color Tinta = new Color32(0x3A, 0x17, 0x09, 255);
    internal static readonly Color Dinding = new Color32(0xC7, 0x8F, 0x5D, 255);

    [MenuItem("Tools/Buat Layar Pilih Level")]
    static void Buat()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Buat Layar Pilih Level", "Tekan Stop dulu, lalu jalankan lagi.", "OK");
            return;
        }
        if (File.Exists(FileScene) &&
            !EditorUtility.DisplayDialog("Buat Layar Pilih Level",
                "Scene PilihLevel sudah ada. Buat ulang dari awal? Perubahan yang kamu lakukan di scene itu akan hilang.",
                "Buat ulang", "Batal"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        AssetDatabase.Refresh();

        // ---------- gambar ----------
        float p2 = 200f;   // gambar diekspor 2x
        Sprite latar = Muat("Latar_PilihLevel", 100f);
        Sprite tombolKembali = Muat("Tombol_Kembali", p2);
        Sprite tombolHalaman = Muat("Tombol_Halaman", p2);
        Sprite penghitung = Muat("Penghitung", p2);
        Sprite papan = Muat("Papan_Judul", p2);
        Sprite kartuTerbuka = Muat("Kartu_Level", p2);
        Sprite kartuTerkunci = Muat("Kartu_Level_Terkunci", p2);
        Sprite lencanaGembok = Muat("Lencana_Gembok", p2);
        Sprite centang = Muat("Centang", p2);
        Sprite bintangIsi = Muat("Bintang_Isi", p2);
        Sprite bintangKosong = Muat("Bintang_Kosong", p2);
        Sprite ikonKoin = Muat("Ikon_Koin", p2);
        Sprite ikonBintang = Muat("Ikon_Bintang", p2);

        Sprite[] semua = { latar, tombolKembali, tombolHalaman, penghitung, papan, kartuTerbuka, kartuTerkunci,
                           lencanaGembok, centang, bintangIsi, bintangKosong, ikonKoin, ikonBintang };
        if (semua.Any(s => s == null))
        {
            EditorUtility.DisplayDialog("Buat Layar Pilih Level",
                "Ada gambar yang belum terbaca di folder Assets/UI/Level. Tunggu Unity selesai memuat, lalu coba lagi.", "OK");
            return;
        }

        // ---------- font dan gaya teks ----------
        TMP_FontAsset font = BuatFontAsset();
        Material gayaKrem = BuatGaya(font, "Krem Garis", Krem, true);
        Material gayaCokelat = BuatGaya(font, "Cokelat", Tinta, false);

        // ---------- scene baru ----------
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject kamera = new GameObject("Main Camera");
        kamera.tag = "MainCamera";
        Camera cam = kamera.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Dinding;
        cam.orthographic = true;
        cam.orthographicSize = 5f;                               // sama dengan kamera di scene BURGER 3
        kamera.transform.position = new Vector3(0f, 0f, -10f);
        kamera.AddComponent<AudioListener>();

        GameObject sistem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.UI.InputSystemUIInputModule modul = sistem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        modul.AssignDefaultActions();
#else
        sistem.AddComponent<StandaloneInputModule>();
#endif

        GameObject kanvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas kanvas = kanvasGo.GetComponent<Canvas>();
        // Mengikuti kamera (seperti Canvas di scene BURGER 3), supaya ukurannya di Scene view
        // sama dengan benda lain dan tidak membesar sampai 1920 satuan.
        kanvas.renderMode = RenderMode.ScreenSpaceCamera;
        kanvas.worldCamera = cam;
        kanvas.planeDistance = 100f;
        CanvasScaler skala = kanvasGo.GetComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        skala.matchWidthOrHeight = 0.5f;
        Transform induk = kanvasGo.transform;

        PilihLevel pilih = kanvasGo.AddComponent<PilihLevel>();
        pilih.kartuTerbuka = kartuTerbuka;
        pilih.kartuTerkunci = kartuTerkunci;
        pilih.bintangIsi = bintangIsi;
        pilih.bintangKosong = bintangKosong;
        pilih.gayaTerbuka = gayaCokelat;
        pilih.gayaTerkunci = gayaKrem;
        pilih.namaSceneGame = NamaSceneGame;
        if (File.Exists("Assets/Scenes/Lobi.unity")) pilih.namaSceneMenu = "Lobi";

        // latar memenuhi layar, berapa pun rasio layarnya
        Image latarGambar = Gambar("Latar", induk, latar, 960f, 540f, 1920f, 1080f, false);
        RectTransform latarRt = latarGambar.rectTransform;
        latarRt.anchorMin = Vector2.zero;
        latarRt.anchorMax = Vector2.one;
        latarRt.offsetMin = Vector2.zero;
        latarRt.offsetMax = Vector2.zero;

        // ---------- bagian atas layar ----------
        Image kembali = Gambar("Tombol_Kembali", induk, tombolKembali, 130f, 110f, 164f, 164f, true);
        pilih.tombolKembali = BuatTombol(kembali.gameObject);

        Gambar("Penghitung_Koin", induk, penghitung, 397f, 104f, 322f, 116f, false);
        Gambar("Ikon_Koin", induk, ikonKoin, 276f, 98f, 88f, 88f, false);
        pilih.teksKoin = Teks("Teks_Koin", induk, "0", 422f, 98f, 200f, 64f, 46f, font, gayaCokelat);

        Gambar("Penghitung_Bintang", induk, penghitung, 737f, 104f, 322f, 116f, false);
        Gambar("Ikon_Bintang", induk, ikonBintang, 616f, 98f, 88f, 88f, false);
        pilih.teksTotalBintang = Teks("Teks_Bintang", induk, "0 / 30", 762f, 98f, 200f, 64f, 46f, font, gayaCokelat);

        Gambar("Papan_Judul", induk, papan, 960f, 232f, 632f, 156f, false);
        Teks("Teks_Judul", induk, "DUNIA 1", 960f, 224f, 520f, 100f, 68f, font, gayaKrem);

        Image halaman = Gambar("Tombol_Halaman", induk, tombolHalaman, 1750f, 588f, 164f, 164f, true);
        pilih.tombolHalaman = BuatTombol(halaman.gameObject);

        // ---------- sepuluh kartu level (sisanya lewat tombol panah) ----------
        for (int i = 0; i < PilihLevel.KartuPerHalaman; i++)
        {
            int baris = i / 5;
            int kolom = i % 5;
            float x = 390f + 240f * kolom;   // sudut kiri atas kartu pada rancangan 1920x1080
            float y = 372f + 300f * baris;
            int nomor = i + 1;

            Image gambarKartu = Gambar("Level_" + nomor, induk, kartuTerkunci, x + 90f, y + 108f, 212f, 248f, true);
            Transform kartuInduk = gambarKartu.transform;

            KartuLevel k = new KartuLevel();
            k.nomor = nomor;
            k.kartu = gambarKartu;
            k.tombol = BuatTombol(gambarKartu.gameObject);
            k.teksNomor = TeksAnak("Nomor", kartuInduk, nomor.ToString(), 0f, -12f, 170f, 110f, 84f, font, gayaKrem);
            for (int b = 0; b < 3; b++)
                k.bintang[b] = GambarAnak("Bintang_" + (b + 1), kartuInduk, bintangKosong, -44f + 44f * b, 68f, 56f, 56f);
            k.gembok = GambarAnak("Gembok", kartuInduk, lencanaGembok, 60f, -72f, 64f, 64f);
            k.centang = GambarAnak("Centang", kartuInduk, centang, 60f, -72f, 56f, 56f);
            pilih.kartu.Add(k);
        }

        pilih.Segarkan();

        // ---------- simpan dan daftarkan di Build Settings ----------
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, FileScene);
        DaftarkanScene();

        Selection.activeGameObject = kanvasGo;
        Debug.Log("Buat Layar Pilih Level: scene tersimpan di " + FileScene +
                  (font == null ? ". Font Lilita One tidak berhasil dibuat, teks memakai font bawaan TextMeshPro." : "."));
    }

    // ---------- gambar sebagai sprite ----------
    internal static Sprite Muat(string nama, float ppu)
    {
        string path = FolderGambar + nama + ".png";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null)
        {
            Debug.LogWarning("Buat Layar Pilih Level: gambar tidak ditemukan: " + path);
            return null;
        }

        bool ubah = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; ubah = true; }
        if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; ubah = true; }
        if (!Mathf.Approximately(imp.spritePixelsPerUnit, ppu)) { imp.spritePixelsPerUnit = ppu; ubah = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; ubah = true; }
        if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; ubah = true; }
        if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; ubah = true; }
        if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; ubah = true; }
        if (imp.maxTextureSize < 2048) { imp.maxTextureSize = 2048; ubah = true; }
        if (ubah) imp.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---------- font dan gaya ----------
    internal static TMP_FontAsset BuatFontAsset()
    {
        TMP_FontAsset ada = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FileFontAsset);
        if (ada != null) return ada;

        Font font = AssetDatabase.LoadAssetAtPath<Font>(FileFont);
        if (font == null)
        {
            Debug.LogWarning("Buat Layar Pilih Level: file font tidak ditemukan: " + FileFont);
            return null;
        }

        try
        {
            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
            if (fa == null) return null;
            fa.name = "LilitaOne SDF";

            string hilang;
            fa.TryAddCharacters(Karakter, out hilang);

            AssetDatabase.CreateAsset(fa, FileFontAsset);
            if (fa.material != null)
            {
                fa.material.name = "LilitaOne SDF Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
            }
            if (fa.atlasTextures != null)
            {
                for (int i = 0; i < fa.atlasTextures.Length; i++)
                {
                    if (fa.atlasTextures[i] == null) continue;
                    fa.atlasTextures[i].name = "LilitaOne Atlas " + i;
                    AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa);
                }
            }
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Buat Layar Pilih Level: gagal membuat font asset: " + e.Message);
            return null;
        }
    }

    internal static Material BuatGaya(TMP_FontAsset font, string nama, Color wajah, bool garis)
    {
        if (font == null || font.material == null) return null;

        string path = "Assets/Fonts/LilitaOne - " + nama + ".mat";
        // Material yang sudah ada dipakai ulang (bukan dibuat baru), supaya scene lain
        // yang memakainya tidak kehilangan sambungannya.
        Material ada = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool baru = ada == null;

        Material m = baru ? new Material(font.material) : ada;
        m.name = "LilitaOne - " + nama;
        m.SetColor("_FaceColor", wajah);
        if (garis)
        {
            m.EnableKeyword("OUTLINE_ON");
            m.SetFloat("_OutlineWidth", 0.22f);
            m.SetFloat("_OutlineSoftness", 0f);
            m.SetColor("_OutlineColor", Tinta);
        }
        else
        {
            m.SetFloat("_OutlineWidth", 0f);
        }
        if (baru) AssetDatabase.CreateAsset(m, path);
        else EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- elemen UI ----------
    // Posisi diberikan sebagai titik tengah pada rancangan 1920x1080 (sumbu y ke bawah).
    internal static RectTransform Elemen(string nama, Transform induk, float tengahX, float tengahY, float lebar, float tinggi)
    {
        GameObject go = new GameObject(nama, typeof(RectTransform));
        go.transform.SetParent(induk, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(lebar, tinggi);
        rt.anchoredPosition = new Vector2(tengahX - 960f, 540f - tengahY);
        return rt;
    }

    // Anak dari sebuah elemen: posisi relatif terhadap titik tengah induknya (y positif = ke bawah).
    internal static RectTransform ElemenAnak(string nama, Transform induk, float geserX, float geserY, float lebar, float tinggi)
    {
        GameObject go = new GameObject(nama, typeof(RectTransform));
        go.transform.SetParent(induk, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(lebar, tinggi);
        rt.anchoredPosition = new Vector2(geserX, -geserY);
        return rt;
    }

    internal static Image Gambar(string nama, Transform induk, Sprite sprite, float tengahX, float tengahY, float lebar, float tinggi, bool bisaDiklik)
    {
        RectTransform rt = Elemen(nama, induk, tengahX, tengahY, lebar, tinggi);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = bisaDiklik;
        return img;
    }

    internal static Image GambarAnak(string nama, Transform induk, Sprite sprite, float geserX, float geserY, float lebar, float tinggi)
    {
        RectTransform rt = ElemenAnak(nama, induk, geserX, geserY, lebar, tinggi);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    internal static TMP_Text Teks(string nama, Transform induk, string isi, float tengahX, float tengahY, float lebar, float tinggi, float ukuran, TMP_FontAsset font, Material gaya)
    {
        RectTransform rt = Elemen(nama, induk, tengahX, tengahY, lebar, tinggi);
        return GayaTeks(rt, isi, ukuran, font, gaya);
    }

    internal static TMP_Text TeksAnak(string nama, Transform induk, string isi, float geserX, float geserY, float lebar, float tinggi, float ukuran, TMP_FontAsset font, Material gaya)
    {
        RectTransform rt = ElemenAnak(nama, induk, geserX, geserY, lebar, tinggi);
        return GayaTeks(rt, isi, ukuran, font, gaya);
    }

    internal static TMP_Text GayaTeks(RectTransform rt, string isi, float ukuran, TMP_FontAsset font, Material gaya)
    {
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        if (gaya != null) t.fontSharedMaterial = gaya;
        t.text = isi;
        t.fontSize = ukuran;
        t.color = Color.white;   // warna sebenarnya datang dari material (Face Color)
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    internal static Button BuatTombol(GameObject go)
    {
        Button b = go.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        go.AddComponent<TombolKenyal>();
        return b;
    }

    // ---------- Build Settings ----------
    static void DaftarkanScene()
    {
        var daftar = EditorBuildSettings.scenes.ToList();
        daftar.RemoveAll(s => s.path == FileScene);
        // Kalau menu utama sudah ada, dia tetap jadi scene pertama.
        int posisi = daftar.Count > 0 && daftar[0].path == "Assets/Scenes/Lobi.unity" ? 1 : 0;
        daftar.Insert(posisi, new EditorBuildSettingsScene(FileScene, true));

        if (File.Exists(FileSceneGame) && !daftar.Any(s => s.path == FileSceneGame))
            daftar.Insert(1, new EditorBuildSettingsScene(FileSceneGame, true));

        EditorBuildSettings.scenes = daftar.ToArray();
    }
}
