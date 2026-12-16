using UnityEngine;

// Kemajuan pemain, disimpan di PlayerPrefs (tetap ada setelah game ditutup).
public static class DataLevel
{
    public const int JumlahLevel = 20;

    // MODE COBA: semua level terbuka (untuk mencoba hari mana pun). Ubah menjadi true kalau perlu mencoba lagi.
    // Dimatikan: level terbuka satu per satu setelah hari sebelumnya dimenangkan.
    public static readonly bool ModeCoba = false;
    const string KunciTerbuka = "Level_TerbukaSampai";
    const string KunciKoin = "Level_Koin";
    const string KunciPilih = "Level_Dipilih";
    const string AwalanBintang = "Level_Bintang_";

    // Nomor level tertinggi yang sudah terbuka (level 1 selalu terbuka).
    public static int TerbukaSampai
    {
        get { return ModeCoba ? JumlahLevel : Mathf.Clamp(PlayerPrefs.GetInt(KunciTerbuka, 1), 1, JumlahLevel); }
        set { PlayerPrefs.SetInt(KunciTerbuka, Mathf.Clamp(value, 1, JumlahLevel)); }
    }

    // Jadwal menu: nama objek di scene, nama yang ditampilkan, dan hari saat mulai bisa dipakai.
    // Hari 1 cuma roti, daging, dan sayur. Hari 5 dan 10 dapat dua menu sekaligus (hari spesial);
    // hari lain satu per hari, dan Hari 16 sampai 20 tidak ada menu baru.
    static readonly string[] MenuObjek =
    {
        "ASET_Patty_Sapi", "ASET_Selada", "ASET_TOMAT", "ASET_KEJU", "SAMPING_KENTANG",
        "ASET_BAWANG", "SAMPING_KOLA", "ASET_TELUR", "ASET_Acar", "SAMPING_SOSIS",
        "ASET_BACON", "SAMPING_ESKRIM", "ASET_SAUS", "ASET_HAM", "SAMPING_STROBERI", "ASET_CABAI"
    };
    static readonly string[] MenuNama =
    {
        "Daging", "Sayur", "Tomat", "Keju", "Kentang",
        "Bawang", "Kola", "Telur", "Acar", "Sosis",
        "Bacon", "Es Krim", "Saus", "Ham", "Stroberi", "Cabai"
    };
    static readonly int[] MenuHari = { 1, 1, 2, 3, 4,   5, 5, 6, 7, 8,   9, 10, 10, 11, 13, 15 };

    static int CariMenu(string namaObjek)
    {
        for (int i = 0; i < MenuObjek.Length; i++)
            if (string.Equals(MenuObjek[i], namaObjek, System.StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    // Level (hari) saat sebuah bahan atau pendamping mulai bisa dipakai. Objek yang tidak ada di jadwal selalu terbuka.
    public static int LevelBukaMenu(string namaObjek)
    {
        int i = CariMenu(namaObjek);
        return i < 0 ? 1 : MenuHari[i];
    }

    public static string NamaMenu(string namaObjek)
    {
        int i = CariMenu(namaObjek);
        return i < 0 ? namaObjek : MenuNama[i];
    }

    // Bahan pipih dan lebar yang enak ditumpuk dua. Bawang, acar, cabai, selada, dan saus tidak ikut.
    public static bool BisaDobel(string namaObjek)
    {
        switch (namaObjek.ToUpperInvariant())
        {
            case "ASET_PATTY_SAPI":
            case "ASET_KEJU":
            case "ASET_TOMAT":
            case "ASET_TELUR":
            case "ASET_HAM":
                return true;
            default:
                return false;
        }
    }

    // Peluang sebuah pesanan berisi satu bahan dobel: tidak ada di Hari 1 sampai 5, lalu naik pelan.
    public static float PeluangDobel(int level)
    {
        if (level <= 5) return 0f;
        if (level <= 10) return 0.25f;
        if (level <= 15) return 0.35f;
        return 0.45f;
    }

    // Nama objek menu yang baru terbuka tepat di hari ini (kosong di Hari 1).
    public static System.Collections.Generic.List<string> MenuBaru(int level)
    {
        System.Collections.Generic.List<string> hasil = new System.Collections.Generic.List<string>();
        if (level <= 1) return hasil;
        for (int i = 0; i < MenuObjek.Length; i++)
            if (MenuHari[i] == level) hasil.Add(MenuObjek[i]);
        return hasil;
    }

    public static int Koin
    {
        get { return PlayerPrefs.GetInt(KunciKoin, 0); }
        set { PlayerPrefs.SetInt(KunciKoin, Mathf.Max(0, value)); }
    }

    // Level yang dipilih di layar Pilih Level. Dibaca oleh scene permainan.
    public static int LevelDipilih
    {
        get { return PlayerPrefs.GetInt(KunciPilih, 1); }
        set { PlayerPrefs.SetInt(KunciPilih, Mathf.Clamp(value, 1, JumlahLevel)); }
    }

    public static int Bintang(int nomor)
    {
        return PlayerPrefs.GetInt(AwalanBintang + nomor, 0);
    }

    public static int TotalBintang()
    {
        int total = 0;
        for (int i = 1; i <= JumlahLevel; i++) total += Bintang(i);
        return total;
    }

    // Panggil dari scene permainan saat level selesai.
    // Menyimpan bintang terbaik, membuka level berikutnya, dan menambah koin.
    public static void LevelSelesai(int nomor, int bintang, int koinDapat)
    {
        bintang = Mathf.Clamp(bintang, 0, 3);
        if (bintang > Bintang(nomor)) PlayerPrefs.SetInt(AwalanBintang + nomor, bintang);
        if (nomor >= TerbukaSampai) TerbukaSampai = nomor + 1;
        Koin += koinDapat;
        PlayerPrefs.Save();
    }

    // Level gagal: tidak ada bintang dan level berikutnya tidak terbuka, tetapi koin yang sudah diambil tetap masuk.
    public static void LevelGagal(int koinDapat)
    {
        Koin += koinDapat;
        PlayerPrefs.Save();
    }

    // Reset otomatis satu kali: begitu versinya dinaikkan, semua level (bintang) dan koin kembali dari awal
    // saat game pertama dijalankan. Naikkan angkanya kalau mau mengulang reset.
    const int VersiReset = 1;
    const string KunciVersiReset = "Reset_Versi";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ResetSekali()
    {
        if (PlayerPrefs.GetInt(KunciVersiReset, 0) >= VersiReset) return;
        Hapus();
        PlayerPrefs.SetInt(KunciVersiReset, VersiReset);
        PlayerPrefs.Save();
    }

    public static void Hapus()
    {
        PlayerPrefs.DeleteKey(KunciTerbuka);
        PlayerPrefs.DeleteKey(KunciKoin);
        PlayerPrefs.DeleteKey(KunciPilih);
        for (int i = 1; i <= JumlahLevel; i++) PlayerPrefs.DeleteKey(AwalanBintang + i);
        PlayerPrefs.Save();
    }
}
