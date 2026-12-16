using UnityEditor;
using UnityEngine;

// Mengembalikan semua level (bintang, level terbuka) dan koin ke awal kapan saja.
public static class ResetProgres
{
    [MenuItem("Tools/Reset Semua Level dan Koin")]
    static void Reset()
    {
        if (!EditorUtility.DisplayDialog("Reset progres", "Semua bintang, level yang terbuka, dan koin akan dihapus. Lanjutkan?", "Reset", "Batal"))
            return;
        DataLevel.Hapus();
        Debug.Log("Progres direset: level, bintang, dan koin kembali dari awal.");
    }
}
