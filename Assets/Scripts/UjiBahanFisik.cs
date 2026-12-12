// =============================================================================
//  UjiBahanFisik.cs
//  Mata Kuliah : Realitas Virtual dan Realitas Augmentasi (SE.1) - INF124312
//  Pertemuan 12 : Rendering dan Pemodelan Fisik  |  Pengayaan Unity
//  Prodi Informatika - Fakultas Ilmu Komputer - UPN Veteran Jakarta
//
//  BANGKU UJI PHYSIC MATERIAL.
//  Dua angka pada Physic Material - gesekan dan kelentingan - sering diisi
//  dengan menebak. Script ini mengukurnya: bola dijatuhkan dari ketinggian
//  tetap lalu tinggi pantulnya dicatat, dan peti diluncurkan dengan kecepatan
//  tetap lalu jarak berhentinya dicatat.
//
//  Mahasiswa akan menemukan bahwa Bounciness 0,8 tidak menghasilkan pantulan
//  setinggi 80 persen, dan justru pencarian sebabnya yang menjadi pelajaran.
//
//  Catatan versi: pada Unity 2022.3 kelasnya bernama PhysicMaterial.
//  Pada Unity 6 ke atas namanya berubah menjadi PhysicsMaterial.
//
//  Kontrol:
//    1          mode PANTUL
//    2          mode LUNCUR
//    Spasi      menjalankan satu percobaan
//    Panah atas / bawah    mengubah nilai yang sedang diuji
//    Panah kiri / kanan    mengubah ketinggian jatuh atau kecepatan dorong
//    R          mengosongkan catatan
//    B          menyembunyikan atau menampilkan panel
// =============================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class UjiBahanFisik : MonoBehaviour
{
    public enum Mode { PANTUL, LUNCUR }

    [Header("Mode pengujian")]
    public Mode mode = Mode.PANTUL;

    [Header("Nilai yang diuji")]
    [Range(0f, 1f)] public float kelentingan = 0.5f;
    [Range(0f, 1f)] public float gesekan = 0.5f;

    [Header("Keadaan awal percobaan")]
    [Range(0.5f, 8f)] public float tinggiJatuh = 3f;
    [Range(0.5f, 15f)] public float kecepatanDorong = 5f;

    [Header("Letak percobaan")]
    public Vector3 titikUji = new Vector3(0f, 0f, 0f);
    [Range(0.1f, 1f)] public float ukuranBenda = 0.4f;

    [Header("Tampilan")]
    public bool tampilkanPanel = true;

    // --- keadaan internal ---
    struct Catatan
    {
        public Mode mode;
        public float nilaiBahan;
        public float awal;     // tinggi jatuh, atau kecepatan dorong
        public float hasil;    // tinggi pantul, atau jarak berhenti
        public float nisbah;   // hasil dibagi awal
    }

    readonly List<Catatan> _catatan = new List<Catatan>();

    GameObject _benda;
    Rigidbody _rb;
    PhysicMaterial _bahan;
    Material _tampilan;

    bool _sedangUji;
    bool _sudahMenyentuh;
    float _waktuMulai;
    float _puncakTertinggi;
    float _ketinggianIstirahat;
    Vector3 _titikMulaiLuncur;

    void Start()
    {
        _bahan = new PhysicMaterial("BahanUji");
        _tampilan = BuatMaterial(new Color(0f, 0.66f, 0.61f));
        PerbaruiBahan();
    }

    Material BuatMaterial(Color warna)
    {
        Shader sh = null;
        if (GraphicsSettings.currentRenderPipeline != null)
            sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("HDRP/Lit");
        if (sh == null) sh = Shader.Find("Standard");

        var m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", warna);
        if (m.HasProperty("_Color")) m.SetColor("_Color", warna);
        return m;
    }

    /// <summary>
    /// Menyalin kedua angka ke Physic Material.
    ///
    /// Combine sengaja diisi Maximum agar nilai yang diuji benar-benar yang
    /// dipakai. Dengan pengaturan bawaan Average, hasilnya akan tercampur
    /// dengan nilai lantai, dan angka pada tabel menjadi sulit ditafsirkan.
    /// </summary>
    void PerbaruiBahan()
    {
        _bahan.bounciness = kelentingan;
        _bahan.dynamicFriction = gesekan;
        _bahan.staticFriction = gesekan;
        _bahan.bounceCombine = PhysicMaterialCombine.Maximum;
        _bahan.frictionCombine = PhysicMaterialCombine.Maximum;
    }

    void Update()
    {
        BacaKendali();
        if (_sedangUji) PantauPercobaan();
    }

    void BacaKendali()
    {
        if (Input.GetKeyDown(KeyCode.B)) tampilkanPanel = !tampilkanPanel;
        if (Input.GetKeyDown(KeyCode.Alpha1)) mode = Mode.PANTUL;
        if (Input.GetKeyDown(KeyCode.Alpha2)) mode = Mode.LUNCUR;
        if (Input.GetKeyDown(KeyCode.R)) _catatan.Clear();
        if (Input.GetKeyDown(KeyCode.Space) && !_sedangUji) MulaiPercobaan();

        float ubah = 0f;
        if (Input.GetKey(KeyCode.UpArrow)) ubah = Time.deltaTime * 0.6f;
        if (Input.GetKey(KeyCode.DownArrow)) ubah = -Time.deltaTime * 0.6f;

        if (ubah != 0f)
        {
            if (mode == Mode.PANTUL) kelentingan = Mathf.Clamp01(kelentingan + ubah);
            else gesekan = Mathf.Clamp01(gesekan + ubah);
            PerbaruiBahan();
        }

        float ubahAwal = 0f;
        if (Input.GetKey(KeyCode.RightArrow)) ubahAwal = Time.deltaTime * 3f;
        if (Input.GetKey(KeyCode.LeftArrow)) ubahAwal = -Time.deltaTime * 3f;

        if (ubahAwal != 0f)
        {
            if (mode == Mode.PANTUL) tinggiJatuh = Mathf.Clamp(tinggiJatuh + ubahAwal, 0.5f, 8f);
            else kecepatanDorong = Mathf.Clamp(kecepatanDorong + ubahAwal, 0.5f, 15f);
        }
    }

    void MulaiPercobaan()
    {
        if (_benda != null) Destroy(_benda);

        bool pantul = mode == Mode.PANTUL;
        _benda = GameObject.CreatePrimitive(pantul ? PrimitiveType.Sphere : PrimitiveType.Cube);
        _benda.name = pantul ? "BolaUji" : "PetiUji";
        _benda.GetComponent<Renderer>().sharedMaterial = _tampilan;
        _benda.transform.localScale = Vector3.one * ukuranBenda;

        var col = _benda.GetComponent<Collider>();
        col.sharedMaterial = _bahan;

        _ketinggianIstirahat = titikUji.y + ukuranBenda * 0.5f;

        _rb = _benda.AddComponent<Rigidbody>();
        _rb.mass = 1f;

        if (pantul)
        {
            _benda.transform.position = titikUji + Vector3.up * tinggiJatuh;
        }
        else
        {
            _benda.transform.position = titikUji + Vector3.up * (ukuranBenda * 0.5f);
            _titikMulaiLuncur = _benda.transform.position;
            _rb.velocity = Vector3.forward * kecepatanDorong;
        }

        _sedangUji = true;
        _sudahMenyentuh = false;
        _puncakTertinggi = 0f;
        _waktuMulai = Time.time;
    }

    void PantauPercobaan()
    {
        if (_benda == null) { _sedangUji = false; return; }

        if (mode == Mode.PANTUL)
        {
            float y = _benda.transform.position.y;

            // Pantulan baru dihitung setelah benda pernah mendekati lantai.
            if (!_sudahMenyentuh && y <= _ketinggianIstirahat + 0.05f)
                _sudahMenyentuh = true;

            if (_sudahMenyentuh) _puncakTertinggi = Mathf.Max(_puncakTertinggi, y);

            // Percobaan dianggap selesai setelah benda naik lalu turun lagi,
            // atau setelah tiga detik berlalu tanpa pantulan berarti.
            bool selesai = (_sudahMenyentuh && _puncakTertinggi > _ketinggianIstirahat + 0.02f
                            && y < _puncakTertinggi - 0.05f && _rb.velocity.y < 0f)
                           || Time.time - _waktuMulai > 3f;

            if (selesai)
            {
                float tinggiPantul = Mathf.Max(0f, _puncakTertinggi - _ketinggianIstirahat);
                Simpan(kelentingan, tinggiJatuh, tinggiPantul);
                _sedangUji = false;
            }
        }
        else
        {
            // Luncuran dianggap selesai ketika benda praktis berhenti.
            if (_rb.velocity.magnitude < 0.05f || Time.time - _waktuMulai > 8f)
            {
                float jarak = Vector3.Distance(
                    new Vector3(_titikMulaiLuncur.x, 0f, _titikMulaiLuncur.z),
                    new Vector3(_benda.transform.position.x, 0f, _benda.transform.position.z));
                Simpan(gesekan, kecepatanDorong, jarak);
                _sedangUji = false;
            }
        }
    }

    void Simpan(float nilaiBahan, float awal, float hasil)
    {
        _catatan.Add(new Catatan
        {
            mode = mode,
            nilaiBahan = nilaiBahan,
            awal = awal,
            hasil = hasil,
            nisbah = awal > 0.001f ? hasil / awal : 0f,
        });

        if (_catatan.Count > 8) _catatan.RemoveAt(0);
    }

    void OnGUI()
    {
        if (!tampilkanPanel)
        {
            GUI.Label(new Rect(12, Screen.height - 24, 320, 20),
                "panel uji disembunyikan — tekan B",
                new GUIStyle(GUI.skin.label) { fontSize = 11 });
            return;
        }

        var st = new GUIStyle(GUI.skin.box)
        { alignment = TextAnchor.UpperLeft, fontSize = 12, richText = true };

        bool pantul = mode == Mode.PANTUL;
        string judulNilai = pantul ? "kelentingan" : "gesekan";
        float nilai = pantul ? kelentingan : gesekan;
        string judulAwal = pantul ? "tinggi jatuh" : "kecepatan dorong";
        float awal = pantul ? tinggiJatuh : kecepatanDorong;
        string satuanAwal = pantul ? "m" : "m/s";

        string isi =
            $"<b>UJI BAHAN FISIK</b>   mode <color=#f0a821>{mode}</color>   <i>(1 / 2)</i>\n\n" +
            $"{judulNilai,-14} <b>{nilai:F2}</b>   <i>(panah atas-bawah)</i>\n" +
            $"{judulAwal,-14} <b>{awal:F2}</b> {satuanAwal}   <i>(panah kiri-kanan)</i>\n" +
            $"keadaan        {(_sedangUji ? "<color=#f0a821>berjalan</color>" : "siap")}   <i>(Spasi)</i>";

        GUI.Box(new Rect(10, Screen.height - 230, 380, 110), isi, st);

        // Catatan hasil
        string tabel = pantul
            ? "<b>HASIL</b>   kelentingan · jatuh · pantul · nisbah\n"
            : "<b>HASIL</b>   gesekan · kecepatan · jarak · nisbah\n";

        if (_catatan.Count == 0)
        {
            tabel += "\n<size=11>belum ada percobaan. Tekan Spasi.</size>";
        }
        else
        {
            for (int i = _catatan.Count - 1; i >= 0; i--)
            {
                var c = _catatan[i];
                tabel += $"\n{c.nilaiBahan:F2}   {c.awal:F2}   <b>{c.hasil:F2}</b>   " +
                         $"<color=#00d1b2>{c.nisbah * 100f:F0}%</color>   <size=10>{c.mode}</size>";
            }
        }

        GUI.Box(new Rect(Screen.width - 350, Screen.height - 230, 340, 220), tabel, st);

        GUI.Label(new Rect(14, Screen.height - 114, 760, 18),
            "1 pantul · 2 luncur · Spasi jalankan · panah ubah nilai · R hapus catatan · B panel",
            new GUIStyle(GUI.skin.label) { fontSize = 11 });
    }
}
