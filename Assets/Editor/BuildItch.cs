using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Satu klik untuk menyiapkan file itch.io: ganti nama game, simpan, build WebGL, lalu jadikan zip.
public static class BuildItch
{
    const string NamaGame = "Bistro de Burger";
    const string NamaStudio = "Studio One";

    const string GayaPas = @"<style>
      html, body { margin: 0; width: 100%; height: 100%; overflow: hidden; background: #231F20; }
      #unity-container { position: fixed !important; left: 0 !important; top: 0 !important; width: 100% !important; height: 100% !important; transform: none !important; }
      #unity-fullscreen-container { width: 100% !important; height: 100% !important; }
      #unity-canvas { position: absolute !important; left: 50%; top: 50%; transform: translate(-50%, -50%); width: min(100vw, 177.78vh) !important; height: min(100vh, 56.25vw) !important; }
      #unity-footer { display: none !important; }
    </style>
  ";

    [MenuItem("Tools/Build untuk itch.io (Web)")]
    static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Build", "Hentikan Play dulu, lalu coba lagi.", "Oke");
            return;
        }

        PlayerSettings.productName = NamaGame;
        PlayerSettings.companyName = NamaStudio;
        PlayerSettings.WebGL.decompressionFallback = true;   // supaya bisa dimuat di itch.io
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        string akar = Directory.GetParent(Application.dataPath).FullName;
        string folder = Path.Combine(akar, "Build_WebGL");
        string zip = Path.Combine(akar, "Desain", "BistroDeBurger_WebGL.zip");

        BuildPlayerOptions opsi = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !s.path.EndsWith("SampleScene.unity"))
                .Select(s => s.path).ToArray(),
            locationPathName = folder,
            targetGroup = BuildTargetGroup.WebGL,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport laporan = BuildPipeline.BuildPlayer(opsi);
        if (laporan.summary.result != BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Build gagal", "Lihat tulisan merah di Console, lalu kirim screenshot-nya.", "Oke");
            return;
        }

        // Halaman bawaan Unity berukuran tetap 960x600 sehingga terpotong di bingkai yang lebih kecil.
        // Gaya ini membuat game mengikuti ukuran bingkai dengan perbandingan 16:9.
        string halaman = Path.Combine(folder, "index.html");
        File.WriteAllText(halaman, File.ReadAllText(halaman).Replace("</head>", GayaPas + "</head>"));

        Directory.CreateDirectory(Path.GetDirectoryName(zip));
        if (File.Exists(zip)) File.Delete(zip);
        ZipFile.CreateFromDirectory(folder, zip);

        EditorUtility.DisplayDialog("Build selesai", "File untuk itch.io:\n" + zip, "Buka folder");
        EditorUtility.RevealInFinder(zip);
    }
}
