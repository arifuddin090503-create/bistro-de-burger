using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu Tools > Pasang Layar Menang dan Kalah: memasang panel hasil (menang dan kalah)
// ke scene BURGER 3 dari gambar di Assets/UI/Level, lalu menyimpan scene.
// Aman dijalankan berulang: panel lama diganti yang baru.
public static class PasangLayarHasil
{
    const string FileSceneGame = "Assets/BURGER 3.unity";
    const string NamaCanvas = "Canvas_Hasil";
    const float P2 = 200f;   // gambar diekspor 2x

    [MenuItem("Tools/Pasang Layar Menang dan Kalah")]
    static void Pasang()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Pasang Layar Menang dan Kalah", "Tekan Stop dulu, lalu jalankan lagi.", "OK");
            return;
        }
        if (!File.Exists(FileSceneGame))
        {
            EditorUtility.DisplayDialog("Pasang Layar Menang dan Kalah", "Scene " + FileSceneGame + " tidak ditemukan.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        AssetDatabase.Refresh();

        // ---------- gambar ----------
        Sprite latarMenang = BuatLayarPilihLevel.Muat("Latar_Menang", 100f);
        Sprite latarKalah = BuatLayarPilihLevel.Muat("Latar_Kalah", 100f);
        Sprite bintangBesarIsi = BuatLayarPilihLevel.Muat("Bintang_Besar_Isi", P2);
        Sprite bintangBesarKosong = BuatLayarPilihLevel.Muat("Bintang_Besar_Kosong", P2);
        Sprite pitaMenang = BuatLayarPilihLevel.Muat("Pita_Menang", P2);
        Sprite pitaKalah = BuatLayarPilihLevel.Muat("Pita_Kalah", P2);
        Sprite panelHasil = BuatLayarPilihLevel.Muat("Panel_Hasil", P2);
        Sprite ikonBurger = BuatLayarPilihLevel.Muat("Ikon_Burger", P2);
        Sprite ikonKoin = BuatLayarPilihLevel.Muat("Ikon_Koin", P2);
        Sprite jamWeker = BuatLayarPilihLevel.Muat("Jam_Weker", P2);
        Sprite tombolRumah = BuatLayarPilihLevel.Muat("Tombol_Rumah", P2);
        Sprite tombolUlangi = BuatLayarPilihLevel.Muat("Tombol_Ulangi", P2);
        Sprite tombolUlangiHijau = BuatLayarPilihLevel.Muat("Tombol_Ulangi_Hijau", P2);
        Sprite tombolLanjut = BuatLayarPilihLevel.Muat("Tombol_Lanjut", P2);

        Sprite[] semua = { latarMenang, latarKalah, bintangBesarIsi, bintangBesarKosong, pitaMenang, pitaKalah, panelHasil,
                           ikonBurger, ikonKoin, jamWeker, tombolRumah, tombolUlangi, tombolUlangiHijau, tombolLanjut };
        if (semua.Any(s => s == null))
        {
            EditorUtility.DisplayDialog("Pasang Layar Menang dan Kalah",
                "Ada gambar yang belum terbaca di folder Assets/UI/Level. Tunggu Unity selesai memuat, lalu coba lagi.", "OK");
            return;
        }

        // ---------- font dan gaya teks ----------
        TMP_FontAsset font = BuatLayarPilihLevel.BuatFontAsset();
        Material gayaKrem = BuatLayarPilihLevel.BuatGaya(font, "Krem Garis", BuatLayarPilihLevel.Krem, true);
        Material gayaCokelat = BuatLayarPilihLevel.BuatGaya(font, "Cokelat", BuatLayarPilihLevel.Tinta, false);

        // ---------- buka scene permainan ----------
        Scene scene = EditorSceneManager.OpenScene(FileSceneGame, OpenSceneMode.Single);

        GameObject lama = GameObject.Find(NamaCanvas);
        if (lama != null) Object.DestroyImmediate(lama);

        Camera cam = Camera.main;
        if (cam == null) cam = Object.FindAnyObjectByType<Camera>();

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject sistem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            UnityEngine.InputSystem.UI.InputSystemUIInputModule modul = sistem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            modul.AssignDefaultActions();
#else
            sistem.AddComponent<StandaloneInputModule>();
#endif
        }

        // ---------- canvas paling atas ----------
        GameObject kanvasGo = new GameObject(NamaCanvas, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas kanvas = kanvasGo.GetComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceCamera;
        kanvas.worldCamera = cam;
        kanvas.planeDistance = 90f;
        SortingLayer[] lapisan = SortingLayer.layers;
        if (lapisan.Length > 0) kanvas.sortingLayerID = lapisan[lapisan.Length - 1].id;
        kanvas.sortingOrder = 100;
        CanvasScaler skala = kanvasGo.GetComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        skala.matchWidthOrHeight = 0.5f;

        HasilLevel hasil = kanvasGo.AddComponent<HasilLevel>();
        hasil.bintangIsi = bintangBesarIsi;
        hasil.bintangKosong = bintangBesarKosong;

        // ===================== panel menang =====================
        Transform menang = BuatPanel("Panel_Menang", kanvasGo.transform, latarMenang);
        Image bintangKiri = BuatLayarPilihLevel.Gambar("Bintang_Kiri", menang, bintangBesarIsi, 748f, 262f, 230f, 230f, false);
        bintangKiri.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 14f);
        Image bintangTengah = BuatLayarPilihLevel.Gambar("Bintang_Tengah", menang, bintangBesarIsi, 960f, 210f, 270f, 270f, false);
        Image bintangKanan = BuatLayarPilihLevel.Gambar("Bintang_Kanan", menang, bintangBesarIsi, 1172f, 262f, 230f, 230f, false);
        bintangKanan.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -14f);
        hasil.bintangMenang = new[] { bintangKiri, bintangTengah, bintangKanan };

        BuatLayarPilihLevel.Gambar("Pita_Judul", menang, pitaMenang, 960f, 410f, 752f, 172f, false);
        BuatLayarPilihLevel.Teks("Teks_Judul", menang, "HARI SELESAI!", 960f, 402f, 560f, 100f, 72f, font, gayaKrem);

        BuatLayarPilihLevel.Gambar("Panel_Hasil", menang, panelHasil, 960f, 655f, 712f, 322f, false);
        BuatLayarPilihLevel.Gambar("Ikon_Burger", menang, ikonBurger, 830f, 606f, 110f, 92f, false);
        hasil.progresMenang = BuatLayarPilihLevel.Teks("Teks_Progres", menang, "0 / 0", 1015f, 606f, 380f, 80f, 64f, font, gayaCokelat);
        BuatLayarPilihLevel.Gambar("Ikon_Koin", menang, ikonKoin, 880f, 712f, 76f, 76f, false);
        hasil.koinMenang = BuatLayarPilihLevel.Teks("Teks_Koin", menang, "+0", 1010f, 712f, 300f, 80f, 58f, font, gayaCokelat);

        hasil.menangRumah = BuatLayarPilihLevel.BuatTombol(BuatLayarPilihLevel.Gambar("Tombol_Rumah", menang, tombolRumah, 735f, 906f, 178f, 172f, true).gameObject);
        hasil.menangUlangi = BuatLayarPilihLevel.BuatTombol(BuatLayarPilihLevel.Gambar("Tombol_Ulangi", menang, tombolUlangi, 960f, 906f, 178f, 172f, true).gameObject);
        hasil.menangLanjut = BuatLayarPilihLevel.BuatTombol(BuatLayarPilihLevel.Gambar("Tombol_Lanjut", menang, tombolLanjut, 1185f, 906f, 178f, 172f, true).gameObject);
        hasil.panelMenang = menang.gameObject;

        // ===================== panel kalah =====================
        Transform kalah = BuatPanel("Panel_Kalah", kanvasGo.transform, latarKalah);
        BuatLayarPilihLevel.Gambar("Jam_Weker", kalah, jamWeker, 960f, 227f, 340f, 260f, false);
        BuatLayarPilihLevel.Gambar("Pita_Judul", kalah, pitaKalah, 960f, 410f, 752f, 172f, false);
        BuatLayarPilihLevel.Teks("Teks_Judul", kalah, "WAKTU HABIS!", 960f, 402f, 560f, 100f, 66f, font, gayaKrem);

        BuatLayarPilihLevel.Gambar("Panel_Hasil", kalah, panelHasil, 960f, 655f, 712f, 322f, false);
        BuatLayarPilihLevel.Gambar("Ikon_Burger", kalah, ikonBurger, 830f, 606f, 110f, 92f, false);
        hasil.progresKalah = BuatLayarPilihLevel.Teks("Teks_Progres", kalah, "0 / 0", 1015f, 606f, 380f, 80f, 64f, font, gayaCokelat);
        BuatLayarPilihLevel.Gambar("Ikon_Koin", kalah, ikonKoin, 880f, 712f, 76f, 76f, false);
        hasil.koinKalah = BuatLayarPilihLevel.Teks("Teks_Koin", kalah, "+0", 1010f, 712f, 300f, 80f, 58f, font, gayaCokelat);

        hasil.kalahRumah = BuatLayarPilihLevel.BuatTombol(BuatLayarPilihLevel.Gambar("Tombol_Rumah", kalah, tombolRumah, 847f, 906f, 178f, 172f, true).gameObject);
        hasil.kalahUlangi = BuatLayarPilihLevel.BuatTombol(BuatLayarPilihLevel.Gambar("Tombol_Ulangi", kalah, tombolUlangiHijau, 1073f, 906f, 178f, 172f, true).gameObject);
        hasil.panelKalah = kalah.gameObject;

        // panel disembunyikan di editor; HasilLevel menampilkannya saat level berakhir
        menang.gameObject.SetActive(false);
        kalah.gameObject.SetActive(false);

        // ---------- simpan dan daftarkan scene di Build Settings ----------
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        DaftarkanScene();

        Selection.activeGameObject = kanvasGo;
        Debug.Log("Pasang Layar Menang dan Kalah: panel terpasang di scene BURGER 3 dan scene sudah disimpan. " +
                  "Tekan Play, lalu isi target level atau tunggu waktu habis untuk melihat panelnya." +
                  (font == null ? " Font Lilita One tidak berhasil dibuat, teks memakai font bawaan." : ""));
    }

    // Panel yang memenuhi layar, berapa pun rasio layarnya. Isinya memakai titik tengah rancangan 1920x1080.
    static Transform BuatPanel(string nama, Transform induk, Sprite latar)
    {
        GameObject go = new GameObject(nama, typeof(RectTransform));
        go.transform.SetParent(induk, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = BuatLayarPilihLevel.Gambar("Latar", go.transform, latar, 960f, 540f, 1920f, 1080f, true);
        RectTransform lr = img.rectTransform;
        lr.anchorMin = Vector2.zero;
        lr.anchorMax = Vector2.one;
        lr.offsetMin = Vector2.zero;
        lr.offsetMax = Vector2.zero;
        return go.transform;
    }

    static void DaftarkanScene()
    {
        var daftar = EditorBuildSettings.scenes.ToList();
        if (!daftar.Any(s => s.path == FileSceneGame))
            daftar.Add(new EditorBuildSettingsScene(FileSceneGame, true));
        EditorBuildSettings.scenes = daftar.ToArray();
    }
}
