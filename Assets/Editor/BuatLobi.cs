using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UI = BuatLayarPilihLevel;

// Menu Tools > Buat Lobi: membuat scene "Lobi" (menu utama) dari gambar di Assets/UI/Lobi,
// menaruhnya paling atas di Build Settings, dan menyambungkan tombol Kembali di PilihLevel.
public static class BuatLobi
{
    const string Folder = "Assets/UI/Lobi/";
    const string FileScene = "Assets/Scenes/Lobi.unity";
    const string FileScenePilih = "Assets/Scenes/PilihLevel.unity";

    [MenuItem("Tools/Buat Lobi")]
    static void Buat()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Buat Lobi", "Tekan Stop dulu, lalu jalankan lagi.", "OK");
            return;
        }
        if (File.Exists(FileScene) &&
            !EditorUtility.DisplayDialog("Buat Lobi",
                "Scene Lobi sudah ada. Buat ulang dari awal? Perubahan yang kamu lakukan di scene itu akan hilang.",
                "Buat ulang", "Batal"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        AssetDatabase.Refresh();

        Sprite latar = Muat("Lobi_Latar");
        Sprite papan = Muat("Lobi_Papan");
        Sprite kertas = Muat("Lobi_Kertas");
        Sprite sorotan = Muat("Lobi_Sorotan");
        Sprite kotak = Muat("Lobi_Kotak");
        Sprite[] teksMenu = { Muat("Lobi_Teks_0"), Muat("Lobi_Teks_1"), Muat("Lobi_Teks_2"), Muat("Lobi_Teks_3") };
        Sprite lampuMati = Muat("Lobi_Lampu_Mati");
        Sprite buka = Muat("Lobi_Open");
        Sprite tutupToko = Muat("Lobi_Closed");
        Sprite centang = Muat("Lobi_Centang");
        Sprite panel = Muat("Lobi_Panel");
        Sprite tombol = Muat("Lobi_Tombol");
        if (new[] { latar, papan, kertas, sorotan, kotak, centang, panel, tombol, lampuMati, buka, tutupToko }.Concat(teksMenu).Any(s => s == null))
        {
            EditorUtility.DisplayDialog("Buat Lobi",
                "Ada gambar yang belum terbaca di folder Assets/UI/Lobi. Tunggu Unity selesai memuat, lalu coba lagi.", "OK");
            return;
        }

        TMP_FontAsset font = UI.BuatFontAsset();
        Material krem = UI.BuatGaya(font, "Krem Garis", UI.Krem, true);
        Material cokelat = UI.BuatGaya(font, "Cokelat", UI.Tinta, false);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject kamera = new GameObject("Main Camera");
        kamera.tag = "MainCamera";
        Camera cam = kamera.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0xEB, 0xCC, 0xA0, 255);
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        kamera.transform.position = new Vector3(0f, 0f, -10f);
        kamera.AddComponent<AudioListener>();

        GameObject sistem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        sistem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
        sistem.AddComponent<StandaloneInputModule>();
#endif

        GameObject kanvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas kanvas = kanvasGo.GetComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceCamera;
        kanvas.worldCamera = cam;
        kanvas.planeDistance = 100f;
        CanvasScaler skala = kanvasGo.GetComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Transform induk = kanvasGo.transform;

        Lobi lobi = kanvasGo.AddComponent<Lobi>();

        // ---------- gambar, urutannya sama dengan desain ----------
        Lapisan("Latar", induk, latar);
        lobi.lampuMati = UI.Gambar("Lampu_Mati", induk, lampuMati, 299f, 568f, 260f, 260f, false);
        lobi.lampuMati.color = new Color(1f, 1f, 1f, 0f);
        Image gambarPapan = Lapisan("Papan_Tulis", induk, papan);
        RectTransform papanRt = gambarPapan.rectTransform;
        Vector2 kaki = new Vector2(0.125f, 0.012f);   // titik goyang: bawah papan
        papanRt.pivot = kaki;
        papanRt.anchoredPosition = new Vector2((kaki.x - 0.5f) * 1920f, (kaki.y - 0.5f) * 1080f);

        // lampu dan papan pintu bisa diklik
        lobi.tombolLampu = PasangTombol(AreaKlik("Tombol_Lampu", induk, 300f, 578f, 100f, 150f).gameObject);

        Image papanPintu = UI.Gambar("Papan_Pintu", induk, buka, 1165f, 570f, 150f, 140f, true);
        RectTransform pintuRt = papanPintu.rectTransform;
        pintuRt.pivot = new Vector2(0.5f, 0.914f);               // berayun dari pakunya
        pintuRt.anchoredPosition += new Vector2(0f, 58f);
        GoyangPapan ayun = papanPintu.gameObject.AddComponent<GoyangPapan>();
        ayun.papan = pintuRt;
        ayun.sudut = 7f;
        lobi.tombolPintu = PasangTombol(papanPintu.gameObject);
        lobi.papanPintu = papanPintu;
        lobi.gambarBuka = buka;
        lobi.gambarTutup = tutupToko;
        // ---------- kertas menu: satu grup supaya turun dan bergoyang bersama ----------
        RectTransform grup = UI.Elemen("Kertas_Menu", induk, 960f, 540f, 1920f, 1080f);
        Vector2 gantungan = new Vector2(0.853f, 1f);
        grup.pivot = gantungan;
        grup.anchoredPosition = new Vector2((gantungan.x - 0.5f) * 1920f, (gantungan.y - 0.5f) * 1080f);
        lobi.kertas = grup;

        UI.Gambar("Kertas", grup, kertas, 960f, 540f, 2240f, 1240f, false);   // lebih besar dari layar
        lobi.sorotan = Lapisan("Sorotan", grup, sorotan).rectTransform;
        Lapisan("Kotak", grup, kotak);
        for (int i = 0; i < teksMenu.Length; i++)
            lobi.teksMenu[i] = Lapisan("Teks_" + i, grup, teksMenu[i]).rectTransform;
        lobi.centang = Lapisan("Centang", grup, centang).rectTransform;

        // ---------- area klik (tidak terlihat) ----------
        string[] nama = { "Main", "Pengaturan", "Kredit", "Keluar" };
        for (int i = 0; i < nama.Length; i++)
        {
            Image area = AreaKlik("Tombol_" + nama[i], grup, 1642.5f - 8f * i, 502f + 91.7f * i, 500f, 86f);
            area.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -5f);
            lobi.tombolMenu[i] = PasangTombol(area.gameObject);
            area.gameObject.AddComponent<BarisMenu>();
        }

        Image areaPapan = AreaKlik("Tombol_Papan", induk, 240f, 915f, 240f, 304f);
        lobi.tombolPapan = PasangTombol(areaPapan.gameObject);
        areaPapan.gameObject.AddComponent<GoyangPapan>().papan = papanRt;

        // ---------- jendela kecil ----------
        var tutup = new System.Collections.Generic.List<Button>();

        Transform tips = Jendela("Jendela_Tips", induk, panel, "TIPS PILAH SAMPAH", font, krem);
        lobi.jendelaTips = tips.gameObject;
        lobi.teksTips = Paragraf("Teks_Tips", tips, lobi.tips[0], 960f, 520f, 760f, 280f, 52f, font, cokelat);
        lobi.tipsBerikut = TombolTeks("Tombol_Lagi", tips, tombol, "LAGI", 770f, 760f, 300f, font, krem, out _);
        tutup.Add(TombolTeks("Tombol_Tutup", tips, tombol, "TUTUP", 1150f, 760f, 300f, font, krem, out _));

        Transform atur = Jendela("Jendela_Pengaturan", induk, panel, "PENGATURAN", font, krem);
        lobi.jendelaPengaturan = atur.gameObject;
        TMP_Text teksSuara, teksLayar;
        lobi.tombolSuara = TombolTeks("Tombol_Suara", atur, tombol, "SUARA: NYALA", 960f, 450f, 600f, font, krem, out teksSuara);
        lobi.tombolLayar = TombolTeks("Tombol_Layar", atur, tombol, "LAYAR PENUH: YA", 960f, 590f, 600f, font, krem, out teksLayar);
        lobi.teksSuara = teksSuara;
        lobi.teksLayar = teksLayar;
        tutup.Add(TombolTeks("Tombol_Tutup", atur, tombol, "TUTUP", 960f, 760f, 300f, font, krem, out _));

        Transform kredit = Jendela("Jendela_Kredit", induk, panel, "KREDIT", font, krem);
        lobi.jendelaKredit = kredit.gameObject;
        Paragraf("Teks_Kredit", kredit, "Bistro de Burger\n\nDibuat oleh:\n(tulis nama di sini)",
                 960f, 520f, 760f, 300f, 52f, font, cokelat);
        tutup.Add(TombolTeks("Tombol_Tutup", kredit, tombol, "TUTUP", 960f, 760f, 300f, font, krem, out _));

        lobi.tombolTutup = tutup.ToArray();
        tips.gameObject.SetActive(false);
        atur.gameObject.SetActive(false);
        kredit.gameObject.SetActive(false);

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, FileScene);
        DaftarkanScene();
        SambungkanPilihLevel();

        EditorSceneManager.OpenScene(FileScene, OpenSceneMode.Single);
        Debug.Log("Buat Lobi: selesai. Tekan Play untuk mencoba menu utama.");
    }

    static Sprite Muat(string nama)
    {
        string path = Folder + nama + ".png";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100f;
        // Mipmap + trilinear: tepi tetap halus saat layar lebih kecil dari 1920x1080.
        imp.mipmapEnabled = true;
        imp.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
        imp.mipMapBias = -0.4f;
        imp.alphaIsTransparency = true;
        imp.filterMode = FilterMode.Trilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = 4096;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Image Lapisan(string nama, Transform induk, Sprite sprite)
    {
        return UI.Gambar(nama, induk, sprite, 960f, 540f, 1920f, 1080f, false);
    }

    static Image AreaKlik(string nama, Transform induk, float x, float y, float lebar, float tinggi)
    {
        Image img = UI.Gambar(nama, induk, null, x, y, lebar, tinggi, true);
        img.color = new Color(1f, 1f, 1f, 0f);
        return img;
    }

    static Button PasangTombol(GameObject go)
    {
        Button b = go.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        return b;
    }

    // Latar gelap (menahan klik ke menu) + panel + judul.
    static Transform Jendela(string nama, Transform induk, Sprite panel, string judul, TMP_FontAsset font, Material gaya)
    {
        Image gelap = UI.Gambar(nama, induk, null, 960f, 540f, 4000f, 3000f, true);
        gelap.color = new Color(0.12f, 0.05f, 0.02f, 0.6f);
        UI.Gambar("Panel", gelap.transform, panel, 960f, 540f, 1000f, 700f, false);
        UI.Teks("Judul", gelap.transform, judul, 954f, 295f, 860f, 100f, 70f, font, gaya);
        return gelap.transform;
    }

    static TMP_Text Paragraf(string nama, Transform induk, string isi, float x, float y, float lebar, float tinggi, float ukuran, TMP_FontAsset font, Material gaya)
    {
        TMP_Text t = UI.Teks(nama, induk, isi, x, y, lebar, tinggi, ukuran, font, gaya);
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    static Button TombolTeks(string nama, Transform induk, Sprite sprite, string isi, float x, float y, float lebar, TMP_FontAsset font, Material gaya, out TMP_Text teks)
    {
        Image img = UI.Gambar(nama, induk, sprite, x, y, lebar, 108f, true);
        teks = UI.TeksAnak("Teks", img.transform, isi, 0f, -5f, lebar, 90f, 48f, font, gaya);
        return UI.BuatTombol(img.gameObject);
    }

    // Lobi jadi scene pertama, scene lain tetap pada urutannya.
    static void DaftarkanScene()
    {
        var daftar = EditorBuildSettings.scenes.ToList();
        daftar.RemoveAll(s => s.path == FileScene);
        daftar.Insert(0, new EditorBuildSettingsScene(FileScene, true));
        EditorBuildSettings.scenes = daftar.ToArray();
    }

    static void SambungkanPilihLevel()
    {
        if (!File.Exists(FileScenePilih))
        {
            Debug.LogWarning("Buat Lobi: scene PilihLevel belum ada. Jalankan Tools > Buat Layar Pilih Level.");
            return;
        }
        Scene pilih = EditorSceneManager.OpenScene(FileScenePilih, OpenSceneMode.Single);
        PilihLevel komponen = pilih.GetRootGameObjects()
            .Select(go => go.GetComponentInChildren<PilihLevel>(true))
            .FirstOrDefault(p => p != null);
        if (komponen == null) return;

        komponen.namaSceneMenu = "Lobi";
        EditorUtility.SetDirty(komponen);
        EditorSceneManager.MarkSceneDirty(pilih);
        EditorSceneManager.SaveScene(pilih);
    }
}
