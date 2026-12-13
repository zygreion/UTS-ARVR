// =============================================================================
//  LabDuaTubuh.cs
//  Mata Kuliah : Realitas Virtual dan Realitas Augmentasi (SE.1) - INF124312
//  Pertemuan 12 : Rendering dan Pemodelan Fisik  |  Pengayaan Unity
//  Prodi Informatika - Fakultas Ilmu Komputer - UPN Veteran Jakarta
//
//  ALAT UKUR DUA ANGGARAN.
//  Menampilkan anggaran rendering dan anggaran fisika berdampingan, karena
//  keduanya berjalan pada gelang waktu yang berbeda dan harus dibaca terpisah.
//
//  Yang dijatuhkan selalu berbentuk BOLA, tetapi bentuk collidernya dapat
//  diganti saat program berjalan. Ini disengaja: mahasiswa melihat benda bulat
//  yang bertumpuk seperti kotak, dan gagasan "satu objek, dua tubuh" berhenti
//  menjadi kalimat di slide.
//
//  Kontrol:
//    + atau =   menambah 25 benda
//    -          membuang 25 benda
//    C          berganti bentuk collider
//    F          membekukan atau melepas seluruh benda
//    X          mengosongkan adegan
//    U          menyembunyikan atau menampilkan panel
// =============================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class LabDuaTubuh : MonoBehaviour
{
    public enum BentukCollider { Sphere, Capsule, Box, MeshConvex }

    [Header("Bentuk collider yang sedang dipakai")]
    [Tooltip("Tampilannya tetap bola. Yang berganti hanya tubuh yang dirasakan tabrakan.")]
    public BentukCollider bentuk = BentukCollider.Sphere;

    [Header("Penjatuhan benda")]
    [Range(5, 100)] public int jumlahPerTambah = 25;
    [Range(0.1f, 1.5f)] public float ukuranBenda = 0.4f;
    public Vector3 titikJatuh = new Vector3(0f, 6f, 0f);
    [Range(0.2f, 4f)] public float sebaranJatuh = 1.6f;
    [Range(0.1f, 50f)] public float massaBenda = 1f;

    [Header("Tampilan")]
    public bool tampilkanPanel = true;
    public Color warnaBenda = new Color(0.88f, 0.54f, 0.09f);

    // --- isi adegan ---
    readonly List<Rigidbody> _benda = new List<Rigidbody>();
    Mesh _meshBola;
    Material _material;
    bool _beku;

    // --- gelang render ---
    float _msRerata = 16.7f;

    // --- gelang fisika ---
    int _langkahMenumpuk;        // dihitung di FixedUpdate
    int _langkahBingkaiIni;      // berapa kali fisika berjalan pada bingkai terakhir
    int _langkahDetikIni;
    int _langkahPerDetik;
    float _waktuHitungDetik;

    void Start()
    {
        // Mesh bola diambil sekali dari primitif, lalu dipakai ulang oleh
        // seluruh benda. Satu mesh dipakai bersama; yang bertambah hanyalah
        // jumlah objek yang menggambarnya.
        var contoh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _meshBola = contoh.GetComponent<MeshFilter>().sharedMesh;
        Destroy(contoh);

        _material = BuatMaterial(warnaBenda);
    }

    /// <summary>
    /// Shader dipilih menurut pipeline yang benar-benar dipakai proyek.
    /// Tanpa pemeriksaan ini, objek dapat tampil merah muda pada proyek URP.
    /// </summary>
    Material BuatMaterial(Color warna)
    {
        Shader sh = null;
        if (GraphicsSettings.currentRenderPipeline != null)
            sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("HDRP/Lit");
        if (sh == null) sh = Shader.Find("Standard");

        var m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", warna);
        if (m.HasProperty("_Color")) m.SetColor("_Color", warna);
        m.enableInstancing = true;
        return m;
    }

    void FixedUpdate()
    {
        // Gelang fisika. Dipanggil pada laju tetap, bukan mengikuti bingkai.
        _langkahMenumpuk++;
        _langkahDetikIni++;
    }

    void Update()
    {
        // Berapa kali gelang fisika berjalan di antara dua bingkai.
        // Angka inilah bukti paling langsung bahwa keduanya memang terpisah.
        _langkahBingkaiIni = _langkahMenumpuk;
        _langkahMenumpuk = 0;

        if (Time.unscaledTime >= _waktuHitungDetik)
        {
            _waktuHitungDetik = Time.unscaledTime + 1f;
            _langkahPerDetik = _langkahDetikIni;
            _langkahDetikIni = 0;
        }

        _msRerata += (Time.unscaledDeltaTime * 1000f - _msRerata) * 0.05f;

        BacaKendali();
    }

    void BacaKendali()
    {
        if (Input.GetKeyDown(KeyCode.U)) tampilkanPanel = !tampilkanPanel;

        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.Plus)
            || Input.GetKeyDown(KeyCode.KeypadPlus))
            Tambah(jumlahPerTambah);

        if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
            Kurangi(jumlahPerTambah);

        if (Input.GetKeyDown(KeyCode.C))
        {
            bentuk = (BentukCollider)(((int)bentuk + 1) % 4);
            GantiSeluruhCollider();
        }

        if (Input.GetKeyDown(KeyCode.F)) BekukanSemua(!_beku);
        if (Input.GetKeyDown(KeyCode.X)) Kosongkan();
    }

    void Tambah(int n)
    {
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("Benda");
            go.transform.position = titikJatuh + new Vector3(
                Random.Range(-sebaranJatuh, sebaranJatuh),
                Random.Range(0f, sebaranJatuh * 2f),
                Random.Range(-sebaranJatuh, sebaranJatuh));
            go.transform.localScale = Vector3.one * ukuranBenda;

            // --- tubuh yang dilihat ---
            go.AddComponent<MeshFilter>().sharedMesh = _meshBola;
            go.AddComponent<MeshRenderer>().sharedMaterial = _material;

            // --- tubuh yang dirasakan ---
            PasangCollider(go);

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = massaBenda;
            rb.isKinematic = _beku;
            _benda.Add(rb);
        }
    }

    /// <summary>
    /// Memasang collider sesuai bentuk yang sedang dipilih.
    ///
    /// Perhatikan bahwa tampilan benda sama sekali tidak ikut berganti.
    /// Bola dengan Box Collider akan bertumpuk seperti kotak dan tidak mau
    /// menggelinding, padahal di layar ia tetap bulat sempurna.
    /// </summary>
    void PasangCollider(GameObject go)
    {
        switch (bentuk)
        {
            case BentukCollider.Box:
                go.AddComponent<BoxCollider>();
                break;

            case BentukCollider.Capsule:
                go.AddComponent<CapsuleCollider>();
                break;

            case BentukCollider.MeshConvex:
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = _meshBola;
                // Wajib convex. Mesh Collider biasa tidak dapat dipakai pada
                // benda yang bergerak, dan Unity akan menolaknya.
                mc.convex = true;
                break;

            default:
                go.AddComponent<SphereCollider>();
                break;
        }
    }

    void GantiSeluruhCollider()
    {
        foreach (var rb in _benda)
        {
            if (rb == null) continue;
            var lama = rb.GetComponent<Collider>();
            if (lama != null) Destroy(lama);
            PasangCollider(rb.gameObject);
        }
    }

    void Kurangi(int n)
    {
        for (int i = 0; i < n && _benda.Count > 0; i++)
        {
            int akhir = _benda.Count - 1;
            if (_benda[akhir] != null) Destroy(_benda[akhir].gameObject);
            _benda.RemoveAt(akhir);
        }
    }

    void Kosongkan()
    {
        foreach (var rb in _benda) if (rb != null) Destroy(rb.gameObject);
        _benda.Clear();
    }

    /// <summary>
    /// Membekukan seluruh benda dengan menjadikannya kinematic.
    ///
    /// Inilah percobaan tiga puluh detik dari slide 14: bila laju bingkai
    /// langsung membaik setelah dibekukan, yang berat adalah fisika. Bila
    /// tetap rendah, yang berat adalah rendering.
    /// </summary>
    void BekukanSemua(bool nyala)
    {
        _beku = nyala;
        foreach (var rb in _benda)
            if (rb != null) rb.isKinematic = nyala;
    }

    void HitungIsiAdegan(out int segitigaRender, out int segitigaCollider,
                         out int terjaga, out int tidur)
    {
        segitigaRender = 0;
        segitigaCollider = 0;
        terjaga = 0;
        tidur = 0;

        foreach (var mf in FindObjectsOfType<MeshFilter>())
        {
            var m = mf.sharedMesh;
            var r = mf.GetComponent<Renderer>();
            if (m == null || r == null || !r.enabled) continue;
            for (int i = 0; i < m.subMeshCount; i++)
                segitigaRender += (int)(m.GetIndexCount(i) / 3);
        }

        foreach (var mc in FindObjectsOfType<MeshCollider>())
        {
            var m = mc.sharedMesh;
            if (m == null || !mc.enabled) continue;
            for (int i = 0; i < m.subMeshCount; i++)
                segitigaCollider += (int)(m.GetIndexCount(i) / 3);
        }

        foreach (var rb in _benda)
        {
            if (rb == null) continue;
            if (rb.IsSleeping() || rb.isKinematic) tidur++;
            else terjaga++;
        }
    }

    void OnGUI()
    {
        if (!tampilkanPanel)
        {
            GUI.Label(new Rect(12, 8, 320, 20),
                "panel disembunyikan — tekan U",
                new GUIStyle(GUI.skin.label) { fontSize = 11 });
            return;
        }

        HitungIsiAdegan(out int triRender, out int triCollider, out int terjaga, out int tidur);

        float fps = _msRerata > 0.01f ? 1000f / _msRerata : 0f;
        string warnaFps = fps >= 60f ? "#00d1b2" : fps >= 30f ? "#f0a821" : "#ff6b6b";
        string warnaBeku = _beku ? "#f0a821" : "#00d1b2";

        var st = new GUIStyle(GUI.skin.box)
        { alignment = TextAnchor.UpperLeft, fontSize = 12, richText = true };

        // --- panel kiri: gelang render ---
        string kiri =
            "<b>ANGGARAN RENDERING</b>\n" +
            "<size=11>gelang Update, mengikuti laju bingkai</size>\n\n" +
            $"segitiga render   {triRender:N0}\n" +
            $"objek digambar    {_benda.Count + 1}\n" +
            $"waktu bingkai     {_msRerata:F1} ms\n" +
            $"laju              <color={warnaFps}>{fps:F0} FPS</color>";

        GUI.Box(new Rect(10, 10, 320, 136), kiri, st);

        // --- panel kanan: gelang fisika ---
        string kanan =
            "<b>ANGGARAN FISIKA</b>\n" +
            "<size=11>gelang FixedUpdate, laju tetap</size>\n\n" +
            $"bentuk collider   <color=#f0a821>{bentuk}</color>   <i>(C)</i>\n" +
            $"segitiga collider {triCollider:N0}\n" +
            $"rigidbody         {_benda.Count}  —  terjaga <b>{terjaga}</b>, tidur {tidur}\n" +
            $"langkah / detik   {_langkahPerDetik}\n" +
            $"langkah / bingkai {_langkahBingkaiIni}\n" +
            $"keadaan           <color={warnaBeku}>{(_beku ? "BEKU" : "berjalan")}</color>   <i>(F)</i>";

        GUI.Box(new Rect(Screen.width - 350, 10, 340, 168), kanan, st);

        GUI.Label(new Rect(14, 152, 760, 18),
            "+ tambah 25 · - kurang 25 · C ganti collider · F bekukan · X kosongkan · U panel",
            new GUIStyle(GUI.skin.label) { fontSize = 11 });

        if (bentuk != BentukCollider.Sphere && _benda.Count > 0)
        {
            GUI.color = new Color(1f, 0.93f, 0.85f);
            GUI.Box(new Rect(Screen.width / 2f - 250f, Screen.height - 54f, 500f, 44f),
                $"Tampilannya bola, tetapi tubuh fisiknya {bentuk}.\n" +
                "Perhatikan bahwa benda bulat ini tidak mau menggelinding.",
                new GUIStyle(GUI.skin.box) { fontSize = 11, alignment = TextAnchor.MiddleCenter });
            GUI.color = Color.white;
        }
    }
}
