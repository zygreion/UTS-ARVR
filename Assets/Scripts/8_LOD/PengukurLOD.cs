// =============================================================================
//  PengukurLOD.cs
//  Mata Kuliah : Realitas Virtual dan Realitas Augmentasi (SE.1) - INF124312
//  Pertemuan 12 : Rendering dan Pemodelan Fisik  |  Latihan 6 - LOD yang Terukur
//  Prodi Informatika - Fakultas Ilmu Komputer - UPN Veteran Jakarta
//
//  ALAT UKUR LEVEL OF DETAIL (LOD).
//  Menyusun barisan prefab BendaLOD (Tingkat0 Sphere, Tingkat1 Capsule,
//  Tingkat2 Cube + Culled) dan membaca penghitung segitiga resmi Unity
//  (sama dengan jendela Stats) serta waktu bingkai secara langsung.
//
//  Kontrol:
//    + atau =          menambah 1 baris benda LOD
//    0                 langsung menambah 10 baris benda LOD
//    -                 mengurangi 1 baris benda LOD
//    L                 berpindah LOD menyala <-> Dipaksa LOD 0
//    M                 menyalakan / mematikan Fade Mode (CrossFade)
//    X                 mengosongkan seluruh baris
//    U                 menyembunyikan atau menampilkan panel
// =============================================================================

using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

public class PengukurLOD : MonoBehaviour
{
    [Header("Prefab benda bertingkat (LOD Group)")]
    [Tooltip("Seret prefab BendaLOD ke sini.")]
    public GameObject prefabBenda;

    [Header("Susunan barisan")]
    [Range(1, 20)] public int bendaPerBaris = 10;
    [Range(1, 20)] public int maksBaris = 12;
    [Range(0.1f, 2f)] public float ukuranBenda = 0.20f;
    [Range(0.2f, 3f)] public float jarakKolom = 0.38f;
    [Range(0.5f, 5f)] public float jarakBaris = 1.35f;

    [Header("Tampilan")]
    public bool tampilkanPanel = true;

    // --- isi adegan ---
    readonly List<List<LODGroup>> _baris = new List<List<LODGroup>>();
    bool _paksaLod0;
    bool _fadeMenyala;

    // --- pengukuran render ---
    ProfilerRecorder _segitigaRecorder;
    float _msRerata = 16.7f;
    long _segitigaSaatIni;
    int _bingkaiSetelahUbah;
    long _catatTriLodMenyala = -1;
    long _catatTriPaksaLod0 = -1;

    // --- gaya GUI (diinisialisasi sekali di OnGUI) ---
    GUIStyle _gayaKotak;
    GUIStyle _gayaPetunjuk;

    public int JumlahBaris => _baris.Count;
    public int TotalBenda => _baris.Count * bendaPerBaris;
    public bool PaksaLod0 => _paksaLod0;
    public bool FadeMenyala => _fadeMenyala;

    void OnEnable()
    {
        _segitigaRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
    }

    void OnDisable()
    {
        if (_segitigaRecorder.Valid) _segitigaRecorder.Dispose();
    }

    void Update()
    {
        _msRerata += (Time.unscaledDeltaTime * 1000f - _msRerata) * 0.05f;
        _segitigaSaatIni = BacaSegitigaUnity();

        if (_baris.Count > 0)
        {
            if (_bingkaiSetelahUbah > 0)
            {
                _bingkaiSetelahUbah--;
            }
            else
            {
                if (_paksaLod0) _catatTriPaksaLod0 = _segitigaSaatIni;
                else _catatTriLodMenyala = _segitigaSaatIni;
            }
        }

        BacaKendali();
    }

    /// <summary>
    /// Mengambil angka segitiga digambar langsung dari penghitung resmi Unity,
    /// sama persis dengan angka Tris pada jendela Stats di Game View.
    /// </summary>
    long BacaSegitigaUnity()
    {
#if UNITY_EDITOR
        return UnityEditor.UnityStats.triangles;
#else
        return _segitigaRecorder.Valid ? _segitigaRecorder.LastValue : 0;
#endif
    }

    void BacaKendali()
    {
        if (Input.GetKeyDown(KeyCode.U)) tampilkanPanel = !tampilkanPanel;

        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.Plus)
            || Input.GetKeyDown(KeyCode.KeypadPlus))
            TambahBaris();

        if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
        {
            for (int i = 0; i < 10; i++) TambahBaris();
        }

        if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
            KurangiBaris();

        if (Input.GetKeyDown(KeyCode.L))
            AturPaksaLod0(!_paksaLod0);

        if (Input.GetKeyDown(KeyCode.M))
            AturFadeMode(!_fadeMenyala);

        if (Input.GetKeyDown(KeyCode.X))
            Kosongkan();
    }

    public void TambahBaris()
    {
        if (prefabBenda == null) return;
        if (_baris.Count >= maksBaris) return;

        int indeksBaris = _baris.Count;
        var daftarBaris = new List<LODGroup>(bendaPerBaris);
        float geserTengah = (bendaPerBaris - 1) * 0.5f * jarakKolom;

        for (int kolom = 0; kolom < bendaPerBaris; kolom++)
        {
            Vector3 posisiLokal = new Vector3(
                kolom * jarakKolom - geserTengah,
                0f,
                indeksBaris * jarakBaris);
            Vector3 posisiDunia = transform.TransformPoint(posisiLokal);

            GameObject obj = Instantiate(prefabBenda, posisiDunia, transform.rotation, transform);
            obj.name = $"BendaLOD_B{indeksBaris + 1}_K{kolom + 1}";
            obj.transform.localScale = Vector3.one * ukuranBenda;

            LODGroup lod = obj.GetComponent<LODGroup>();
            if (lod != null)
            {
                TerapkanPengaturanLod(lod);
                daftarBaris.Add(lod);
            }
        }

        _baris.Add(daftarBaris);
        ResetCatatanPerbandingan();
    }

    public void KurangiBaris()
    {
        if (_baris.Count == 0) return;

        int akhir = _baris.Count - 1;
        foreach (var lod in _baris[akhir])
        {
            if (lod != null) Destroy(lod.gameObject);
        }
        _baris.RemoveAt(akhir);
        ResetCatatanPerbandingan();
    }

    public void Kosongkan()
    {
        foreach (var baris in _baris)
        {
            foreach (var lod in baris)
            {
                if (lod != null) Destroy(lod.gameObject);
            }
        }
        _baris.Clear();
        ResetCatatanPerbandingan();
    }

    public void AturPaksaLod0(bool paksa)
    {
        _paksaLod0 = paksa;
        foreach (var baris in _baris)
        {
            foreach (var lod in baris)
            {
                if (lod != null) lod.ForceLOD(_paksaLod0 ? 0 : -1);
            }
        }
        _bingkaiSetelahUbah = 3;
    }

    public void AturFadeMode(bool nyala)
    {
        _fadeMenyala = nyala;
        foreach (var baris in _baris)
        {
            foreach (var lod in baris)
            {
                if (lod != null) TerapkanPengaturanLod(lod);
            }
        }
    }

    void TerapkanPengaturanLod(LODGroup lod)
    {
        lod.fadeMode = _fadeMenyala ? LODFadeMode.CrossFade : LODFadeMode.None;
        lod.animateCrossFading = _fadeMenyala;
        lod.ForceLOD(_paksaLod0 ? 0 : -1);
    }

    void ResetCatatanPerbandingan()
    {
        _catatTriLodMenyala = -1;
        _catatTriPaksaLod0 = -1;
        _bingkaiSetelahUbah = 3;
    }

    /// <summary>
    /// Menghitung distribusi tingkat LOD aktif berdasarkan kamera utama
    /// menggunakan rumus tinggi relatif layar yang sama dengan Unity LODGroup.
    /// </summary>
    void HitungSebaranLod(out int nLod0, out int nLod1, out int nLod2, out int nCulled, out float jarakBarisPertama)
    {
        nLod0 = nLod1 = nLod2 = nCulled = 0;
        jarakBarisPertama = 0f;

        Camera cam = Camera.main;
        if (cam == null || _baris.Count == 0) return;

        jarakBarisPertama = Vector3.Distance(cam.transform.position, transform.position);

        float faktorFov = 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float bias = QualitySettings.lodBias;

        foreach (var baris in _baris)
        {
            foreach (var lod in baris)
            {
                if (lod == null) continue;
                if (_paksaLod0)
                {
                    nLod0++;
                    continue;
                }

                Vector3 pusat = lod.transform.TransformPoint(lod.localReferencePoint);
                float jarak = Mathf.Max(0.001f, Vector3.Distance(cam.transform.position, pusat));
                Vector3 ls = lod.transform.lossyScale;
                float skalaMaks = Mathf.Max(Mathf.Abs(ls.x), Mathf.Max(Mathf.Abs(ls.y), Mathf.Abs(ls.z)));
                float tinggiRelatif = (lod.size * skalaMaks * bias) / (jarak * faktorFov);

                LOD[] tingkat = lod.GetLODs();
                if (tingkat.Length >= 1 && tinggiRelatif >= tingkat[0].screenRelativeTransitionHeight)
                    nLod0++;
                else if (tingkat.Length >= 2 && tinggiRelatif >= tingkat[1].screenRelativeTransitionHeight)
                    nLod1++;
                else if (tingkat.Length >= 3 && tinggiRelatif >= tingkat[2].screenRelativeTransitionHeight)
                    nLod2++;
                else
                    nCulled++;
            }
        }
    }

    void OnGUI()
    {
        if (_gayaKotak == null)
        {
            _gayaKotak = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = 12,
                richText = true,
                padding = new RectOffset(10, 10, 8, 8)
            };
        }

        if (_gayaPetunjuk == null)
        {
            _gayaPetunjuk = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                richText = true
            };
        }

        if (!tampilkanPanel)
        {
            GUI.Label(new Rect(12, Screen.height - 24, 340, 20),
                "panel pengukur LOD disembunyikan — tekan U", _gayaPetunjuk);
            return;
        }

        float fps = _msRerata > 0.01f ? 1000f / _msRerata : 0f;
        string warnaFps = fps >= 60f ? "#00d1b2" : fps >= 30f ? "#f0a821" : "#ff6b6b";
        string warnaMode = _paksaLod0 ? "#ff6b6b" : "#00d1b2";
        string labelMode = _paksaLod0 ? "DIPAKSA LOD 0" : "LOD menyala (jarak)";
        string labelFade = _fadeMenyala ? "<color=#00d1b2>CrossFade</color>" : "None";

        HitungSebaranLod(out int n0, out int n1, out int n2, out int nCulled, out float jarak1);

        string barisHemat = "";
        if (_catatTriLodMenyala >= 0 && _catatTriPaksaLod0 > 0)
        {
            float hemat = (1f - (float)_catatTriLodMenyala / _catatTriPaksaLod0) * 100f;
            barisHemat = $"\npenghematan LOD   <color=#00d1b2><b>{hemat:F1}%</b></color>  <size=10>({_catatTriLodMenyala:N0} vs {_catatTriPaksaLod0:N0})</size>";
        }

        string peringatanPrefab = prefabBenda == null
            ? "\n<color=#ff6b6b>Seret prefab BendaLOD ke field Prefab Benda!</color>"
            : "";

        string isi =
            "<b>PENGUKUR LOD (LATIHAN 6)</b>\n" +
            "<size=11>penghitung segitiga resmi Unity (cocok dengan Stats)</size>\n\n" +
            $"keadaan           <color={warnaMode}><b>{labelMode}</b></color>   <i>(L)</i>\n" +
            $"fade mode         {labelFade}   <i>(M)</i>\n" +
            $"baris / benda     <b>{_baris.Count}</b> baris ({TotalBenda} benda)   <i>(+ / -)</i>\n" +
            $"segitiga digambar <b>{_segitigaSaatIni:N0}</b>\n" +
            $"waktu bingkai     <b>{_msRerata:F1} ms</b>  <color={warnaFps}>({fps:F0} FPS)</color>\n" +
            $"jarak baris 1     <b>{jarak1:F2} m</b>\n" +
            $"sebaran           Bola <b>{n0}</b> · Kapsul <b>{n1}</b> · Kubus <b>{n2}</b> · Culled <b>{nCulled}</b>" +
            barisHemat +
            peringatanPrefab;

        float tinggiKotak = string.IsNullOrEmpty(barisHemat) && string.IsNullOrEmpty(peringatanPrefab) ? 204f : 226f;
        float yKotak = Screen.height - tinggiKotak - 28f;
        GUI.Box(new Rect(10f, yKotak, 420f, tinggiKotak), isi, _gayaKotak);

        GUI.Label(new Rect(14f, Screen.height - 24f, 820f, 20f),
            "+ tambah 1 baris · 0 tambah 10 baris · - kurang baris · L paksa LOD 0 · M Fade Mode · X kosongkan · U panel",
            _gayaPetunjuk);
    }
}
