using UnityEngine;

// Efek suara permainan. Semua bunyi dibuat lewat kode (tidak perlu file suara).
// Volume dibaca dari PlayerPrefs "volume_efek" (0 sampai 1); nanti bisa dihubungkan ke menu Pengaturan.
public static class Suara
{
    const int Laju = 44100;
    const string KunciVolume = "volume_efek";

    static AudioSource sumber;
    static AudioClip[] pop, bintang;
    static AudioClip salah, ketuk, selesai, ting, sorak, gagal, menang, kalah;
    static AudioClip klik, sentuh, detik, habis, target, bel, mulai, kertas;
    static bool siap;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { sumber = null; sumberMusik = null; musik = null; siap = false; }

    public static float Volume
    {
        get { return PlayerPrefs.GetFloat(KunciVolume, 1f); }
        set { PlayerPrefs.SetFloat(KunciVolume, Mathf.Clamp01(value)); }
    }

    // ---------- yang dipanggil game ----------
    // Siapkan() dijalankan dulu di tiap fungsi, supaya bunyinya sudah ada saat dipakai pertama kali.
    public static void Pop(int urutan) { Siapkan(); Putar(pop[Mathf.Clamp(urutan, 0, pop.Length - 1)]); }
    public static void Salah() { Siapkan(); Putar(salah); }
    public static void Ketuk() { Siapkan(); Putar(ketuk); }
    public static void Selesai() { Siapkan(); Putar(selesai); }
    public static void Ting() { Siapkan(); Putar(ting); }
    public static void Sorak() { Siapkan(); Putar(sorak); }
    public static void Gagal() { Siapkan(); Putar(gagal); }
    public static void Bintang(int urutan) { Siapkan(); Putar(bintang[Mathf.Clamp(urutan, 0, bintang.Length - 1)]); }
    public static void Menang() { Siapkan(); Putar(menang); }
    public static void Kalah() { Siapkan(); Putar(kalah); }
    public static void Klik() { Siapkan(); Putar(klik); }          // tombol ditekan
    public static void Sentuh() { Siapkan(); Putar(sentuh); }      // kursor di atas tombol
    public static void Detik() { Siapkan(); Putar(detik); }        // 10 detik terakhir
    public static void Habis() { Siapkan(); Putar(habis); }        // waktu habis
    public static void Target() { Siapkan(); Putar(target); }      // target bendera tercapai
    public static void Bel() { Siapkan(); Putar(bel); }            // pelanggan baru datang
    public static void Mulai() { Siapkan(); Putar(mulai); }        // level dimulai
    public static void Kertas() { Siapkan(); Putar(kertas); }      // kertas informasi jatuh

    static void Putar(AudioClip klip)
    {
        if (klip != null && Volume > 0f) sumber.PlayOneShot(klip, Volume);
    }

    // ---------- musik latar (dibuat lewat kode, berulang terus) ----------
    static AudioSource sumberMusik;
    static AudioClip musik;
    const string KunciMusik = "volume_musik";
    const float PorsiMusik = 0.5f;   // cukup terdengar, efek tetap di atasnya

    public static float VolumeMusik
    {
        get { return PlayerPrefs.GetFloat(KunciMusik, 1f); }
        set { PlayerPrefs.SetFloat(KunciMusik, Mathf.Clamp01(value)); if (sumberMusik != null) sumberMusik.volume = PorsiMusik * Mathf.Clamp01(value); }
    }

    public static void MulaiMusik()
    {
        Siapkan();
        if (musik == null) musik = BuatMusik();
        if (sumberMusik == null) sumberMusik = sumber.gameObject.AddComponent<AudioSource>();
        sumberMusik.clip = musik;
        sumberMusik.loop = true;
        sumberMusik.playOnAwake = false;
        sumberMusik.volume = PorsiMusik * VolumeMusik;
        if (!sumberMusik.isPlaying) sumberMusik.Play();
    }

    public static void HentikanMusik()
    {
        if (sumberMusik != null) sumberMusik.Stop();
    }

    static float Frek(int midi) { return 440f * Mathf.Pow(2f, (midi - 69) / 12f); }

    // Empat akord (C, Am, F, G), masing-masing dua birama, 100 bpm: bas lembut, petikan naik turun, dan lonceng.
    static AudioClip BuatMusik()
    {
        int[][] akord =
        {
            new[] { 60, 64, 67, 72 },
            new[] { 57, 60, 64, 69 },
            new[] { 57, 60, 65, 69 },
            new[] { 55, 59, 62, 67 }
        };
        int[] bas = { 36, 33, 29, 31 };
        int[] pola = { 0, 1, 2, 3, 2, 1, 2, 1 };
        const float Birama = 2.4f, Perdelapan = 0.3f;

        return Buat("musik", Birama * 8f, b =>
        {
            for (int bar = 0; bar < 8; bar++)
            {
                int a = bar / 2;
                float awal = bar * Birama;
                Nada(b, awal, Frek(bas[a] + 12), Frek(bas[a] + 12), 0.9f, 0.11f, 0);
                Nada(b, awal + Birama / 2f, Frek(bas[a] + 12), Frek(bas[a] + 12), 0.9f, 0.09f, 0);
                for (int e = 0; e < 8; e++)
                {
                    float t = awal + e * Perdelapan;
                    float f = Frek(akord[a][pola[e]] + 12);   // satu oktaf lebih tinggi supaya melodinya jelas
                    Nada(b, t, f, f, 0.34f, 0.18f, 1);
                    if (e % 2 == 1) Derau(b, t, 0.03f, 0.012f);   // desir kecil di ketukan lemah
                }
                if (bar % 2 == 0)
                    Nada(b, awal, Frek(akord[a][3] + 24), Frek(akord[a][3] + 24), 1.2f, 0.06f, 0);   // lonceng tinggi
            }
        });
    }

    // ---------- pembuatan bunyi ----------
    static void Siapkan()
    {
        if (sumber == null)
        {
            GameObject go = new GameObject("Suara_Efek");
            Object.DontDestroyOnLoad(go);
            sumber = go.AddComponent<AudioSource>();
            sumber.playOnAwake = false;
            sumber.spatialBlend = 0f;
        }
        if (siap) return;
        siap = true;
        Debug.Log("Suara: efek suara siap. AudioListener.volume=" + AudioListener.volume + ", volume_efek=" + Volume +
                  ", pengaturan lobi suara_nyala=" + PlayerPrefs.GetInt("suara_nyala", 1));

        pop = new AudioClip[6];
        for (int i = 0; i < pop.Length; i++)
        {
            float f = 480f * Mathf.Pow(1.122f, i * 2f);   // naik tiap bahan
            pop[i] = Buat("pop" + i, 0.12f, b => { Nada(b, 0f, f, f * 1.6f, 0.11f, 0.5f, 0); Derau(b, 0f, 0.015f, 0.12f); });
        }
        salah = Buat("salah", 0.22f, b => Nada(b, 0f, 170f, 105f, 0.22f, 0.45f, 2));
        ketuk = Buat("ketuk", 0.12f, b => { Nada(b, 0f, 140f, 90f, 0.1f, 0.6f, 0); Derau(b, 0f, 0.02f, 0.15f); });
        selesai = Buat("selesai", 0.34f, b =>
        {
            Nada(b, 0f, 660f, 660f, 0.14f, 0.45f, 1);
            Nada(b, 0.13f, 880f, 880f, 0.2f, 0.5f, 1);
        });
        ting = Buat("ting", 0.32f, b =>   // di antara versi pertama (terlalu ramai) dan versi kedua (terlalu pelan)
        {
            Nada(b, 0f, 1568f, 1568f, 0.28f, 0.32f, 0);
            Nada(b, 0f, 2349f, 2349f, 0.2f, 0.12f, 0);
        });
        sorak = Buat("sorak", 0.7f, b =>   // diawali jeda 0,3 detik supaya muncul sesudah bunyi burger jadi
        {
            Nada(b, 0.30f, 523f, 523f, 0.1f, 0.4f, 1);
            Nada(b, 0.38f, 659f, 659f, 0.1f, 0.4f, 1);
            Nada(b, 0.46f, 784f, 784f, 0.2f, 0.45f, 1);
        });
        gagal = Buat("gagal", 0.45f, b =>
        {
            Nada(b, 0f, 392f, 380f, 0.17f, 0.45f, 1);
            Nada(b, 0.17f, 294f, 270f, 0.26f, 0.45f, 1);
        });

        klik = Buat("klik", 0.09f, b => { Nada(b, 0f, 620f, 380f, 0.07f, 0.5f, 0); Derau(b, 0f, 0.01f, 0.1f); });
        sentuh = Buat("sentuh", 0.05f, b => Nada(b, 0f, 1500f, 1500f, 0.035f, 0.12f, 0));
        detik = Buat("detik", 0.07f, b => { Nada(b, 0f, 1100f, 1000f, 0.05f, 0.35f, 2); });
        habis = Buat("habis", 0.6f, b =>
        {
            Nada(b, 0f, 220f, 210f, 0.28f, 0.4f, 2);
            Nada(b, 0.3f, 165f, 150f, 0.3f, 0.4f, 2);
        });
        target = Buat("target", 0.7f, b =>
        {
            float[] n = { 784f, 988f, 1319f };
            for (int i = 0; i < n.Length; i++) Nada(b, i * 0.09f, n[i], n[i], i == 2 ? 0.4f : 0.12f, 0.4f, 1);
            Nada(b, 0.18f, 2637f, 2637f, 0.45f, 0.1f, 0);
        });
        bel = Buat("bel", 0.5f, b =>
        {
            Nada(b, 0f, 1319f, 1319f, 0.45f, 0.3f, 0);
            Nada(b, 0f, 1760f, 1760f, 0.3f, 0.12f, 0);
        });
        mulai = Buat("mulai", 0.55f, b =>
        {
            Nada(b, 0f, 392f, 392f, 0.13f, 0.4f, 1);
            Nada(b, 0.13f, 587f, 587f, 0.38f, 0.45f, 1);
        });
        kertas = Buat("kertas", 0.35f, b =>
        {
            Derau(b, 0f, 0.12f, 0.18f);
            Nada(b, 0.09f, 130f, 70f, 0.2f, 0.45f, 0);   // mendarat dengan bunyi "tuk"
        });

        bintang = new AudioClip[3];
        for (int i = 0; i < bintang.Length; i++)
        {
            float f = 700f * Mathf.Pow(1.26f, i);
            bintang[i] = Buat("bintang" + i, 0.5f, b =>
            {
                Nada(b, 0f, 190f, 80f, 0.16f, 0.6f, 0);
                Nada(b, 0.02f, f, f, 0.45f, 0.35f, 0);
                Nada(b, 0.02f, f * 2f, f * 2f, 0.3f, 0.12f, 0);
            });
        }

        menang = Buat("menang", 1.1f, b =>
        {
            float[] n = { 523f, 659f, 784f, 1047f };
            for (int i = 0; i < n.Length; i++)
                Nada(b, i * 0.13f, n[i], n[i], i == 3 ? 0.55f : 0.16f, 0.4f, 1);
            Nada(b, 0.39f, 523f, 523f, 0.6f, 0.2f, 1);
        });
        kalah = Buat("kalah", 1.0f, b =>
        {
            float[] n = { 392f, 349f, 311f, 262f };
            for (int i = 0; i < n.Length; i++)
                Nada(b, i * 0.24f, n[i], n[i] * 0.97f, i == 3 ? 0.4f : 0.26f, 0.42f, 1);
        });
    }

    static AudioClip Buat(string nama, float lama, System.Action<float[]> isi)
    {
        float[] data = new float[Mathf.CeilToInt(lama * Laju)];
        isi(data);
        for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
        AudioClip klip = AudioClip.Create(nama, data.Length, 1, Laju, false);
        klip.SetData(data, 0);
        return klip;
    }

    // Satu nada: frekuensi bergeser dari f1 ke f2, meredam cepat. bentuk: 0 sinus, 1 segitiga, 2 persegi.
    static void Nada(float[] b, float mulai, float f1, float f2, float lama, float volume, int bentuk)
    {
        int awal = Mathf.RoundToInt(mulai * Laju);
        int jumlah = Mathf.RoundToInt(lama * Laju);
        float fase = 0f;
        for (int i = 0; i < jumlah && awal + i < b.Length; i++)
        {
            float t = i / (float)Laju;
            float f = Mathf.Lerp(f1, f2, t / lama);
            fase += f / Laju;
            float g;
            if (bentuk == 1) g = 2f * Mathf.Abs(2f * (fase - Mathf.Floor(fase + 0.5f))) - 1f;
            else if (bentuk == 2) g = Mathf.Sin(2f * Mathf.PI * fase) >= 0f ? 0.6f : -0.6f;
            else g = Mathf.Sin(2f * Mathf.PI * fase);
            float amplop = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-4.5f * t / lama) * Mathf.Clamp01((lama - t) / 0.012f);
            b[awal + i] += g * amplop * volume;
        }
    }

    static void Derau(float[] b, float mulai, float lama, float volume)
    {
        System.Random acak = new System.Random(11);
        int awal = Mathf.RoundToInt(mulai * Laju);
        int jumlah = Mathf.RoundToInt(lama * Laju);
        for (int i = 0; i < jumlah && awal + i < b.Length; i++)
            b[awal + i] += (float)(acak.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-5f * i / jumlah) * volume;
    }
}
