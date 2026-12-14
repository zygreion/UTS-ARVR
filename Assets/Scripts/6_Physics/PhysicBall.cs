using UnityEngine;

/// <summary>
/// Bola yang digerakkan mesin fisika (Pertemuan 12: Rendering dan Pemodelan Fisik).
/// Tampilan (mesh) tetap bola, sedangkan tubuh fisik (collider) dan PhysicMaterial
/// dapat diganti saat Play.
///
/// Kontrol:
///   Klik kiri + tahan  memegang bola; Release untuk melempar mengikuti gerakan
///   F                  melempar ke arah pandang
///   C                  ganti bentuk collider
///   B / V              ganti kelentingan / gesekan
///   R                  Return bola ke titik awal
/// </summary>
public class BolaFisik : MonoBehaviour
{
    public enum ColShape { Sphere, Box, Capsule }

    [Header("Bola")]
    public Vector3 StartPos = new Vector3(-1.2f, 1.5f, -2.2f);
    [Range(0.2f, 1f)] public float diameter = 0.4f;
    [Range(0.1f, 10f)] public float massa = 0.5f;

    [Header("Gaya")]
    public float ThrowSTR = 7f;

    [Header("Area ruang galeri (di luar ini bola kembali)")]
    public Vector3 FieldLimit = new Vector3(10.5f, 6f, 9.5f);

    static readonly float[] Bounce = { 0.2f, 0.5f, 0.8f, 1f };
    static readonly float[] Friction = { 0.1f, 0.4f, 0.8f };

    ColShape shape = ColShape.Sphere;
    int _iBounce = 2;
    int _iFriction = 1;

    Rigidbody _rb;
    Collider _col;
    PhysicMaterial _bahan;
    AudioSource _audio;

    bool _dipegang;
    float _jarakPegang;

    void Start()
    {
        var bola = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bola.name = "Bola_Fisika";
        bola.transform.localScale = Vector3.one * diameter;
        bola.transform.position = StartPos;

        if (ColorUtility.TryParseHtmlString(ProjectConstants.WARNA_UTAMA, out Color warna))
        {
            bola.GetComponent<Renderer>().material.color = warna;
        }

        _col = bola.GetComponent<Collider>();

        _rb = bola.AddComponent<Rigidbody>();
        _rb.mass = massa;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        // Mencegah bola cepat menembus dinding tipis.
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // Bawaan 7 rad/s terlalu lambat untuk bola kecil yang menggelinding.
        _rb.maxAngularVelocity = 30f;

        // Combine Maximum agar nilai bola yang dipakai, tidak dirata-rata dengan lantai.
        _bahan = new PhysicMaterial("Bahan_Bola")
        {
            bounceCombine = PhysicMaterialCombine.Maximum,
            frictionCombine = PhysicMaterialCombine.Maximum
        };
        MatInitial();

        _audio = bola.AddComponent<AudioSource>();
        _audio.spatialBlend = 1f;
        _audio.playOnAwake = false;

        bola.AddComponent<BunyiBentur>().audioSumber = _audio;
    }

    // Masukan dibaca di Update, gaya diberikan di FixedUpdate.
    void Update()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        if (Input.GetMouseButtonDown(0))
        {
            Ray sinar = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(sinar, out RaycastHit kena, 8f) && kena.rigidbody == _rb)
            {
                _dipegang = true;
                _jarakPegang = Mathf.Max(1f, kena.distance);
                _rb.useGravity = false;
            }
        }
        if (_dipegang && Input.GetMouseButtonUp(0)) Release();

        if (Input.GetKeyDown(KeyCode.F))
        {
            Release();
            _rb.velocity = (cam.transform.forward + Vector3.up * 0.25f).normalized * ThrowSTR;
        }

        if (Input.GetKeyDown(KeyCode.C))
        {
            shape = (ColShape)(((int)shape + 1) % 3);
            ColChange();
        }
        if (Input.GetKeyDown(KeyCode.B)) { _iBounce = (_iBounce + 1) % Bounce.Length; MatInitial(); }
        if (Input.GetKeyDown(KeyCode.V)) { _iFriction = (_iFriction + 1) % Friction.Length; MatInitial(); }
        if (Input.GetKeyDown(KeyCode.R)) Return();
    }

    void FixedUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        if (_dipegang)
        {
            // Bola tetap dinamis saat dipegang, sehingga masih tertahan dinding.
            Ray sinar = cam.ScreenPointToRay(Input.mousePosition);
            Vector3 tujuan = sinar.GetPoint(_jarakPegang);
            _rb.velocity = Vector3.ClampMagnitude((tujuan - _rb.position) * 15f, 10f);
        }

        Vector3 p = _rb.position;
        if (p.y < -2f || p.y > FieldLimit.y || Mathf.Abs(p.x) > FieldLimit.x || Mathf.Abs(p.z) > FieldLimit.z)
            Return();
    }

    void Release()
    {
        _dipegang = false;
        _rb.useGravity = true;
    }

    void Return()
    {
        Release();
        _rb.velocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _rb.position = StartPos;
        _rb.transform.position = StartPos;
    }

    void ColChange()
    {
        Destroy(_col);
        GameObject go = _rb.gameObject;
        if (shape == ColShape.Box) _col = go.AddComponent<BoxCollider>();
        else if (shape == ColShape.Capsule) _col = go.AddComponent<CapsuleCollider>();
        else _col = go.AddComponent<SphereCollider>();
        _col.sharedMaterial = _bahan;
        _rb.WakeUp();
    }

    void MatInitial()
    {
        _bahan.bounciness = Bounce[_iBounce];
        _bahan.dynamicFriction = Friction[_iFriction];
        _bahan.staticFriction = Friction[_iFriction];
        _col.sharedMaterial = _bahan;
        if (_rb != null) _rb.WakeUp();
    }

    void OnGUI()
    {
        if (_rb == null) return;

        float x = Screen.width - 330f;
        GUI.Box(new Rect(x, 10f, 320f, 190f), "Bola Fisika (Pertemuan 12)");
        GUI.Label(new Rect(x + 12f, 34f, 300f, 165f),
            "Collider (C): " + shape + "\n" +
            "Kelentingan (B): " + _bahan.bounciness.ToString("F1") + "\n" +
            "Gesekan (V): " + _bahan.dynamicFriction.ToString("F1") + "\n" +
            "Kecepatan: " + _rb.velocity.magnitude.ToString("F2") + " m/s\n\n" +
            "Kecepatan: " + _rb.velocity.magnitude.ToString("F2") + " m/s\n\n" +
            "Klik kiri tahan: pegang, Release: lempar\n" +
            "F: lempar ke depan    R: reset");
    }
}
