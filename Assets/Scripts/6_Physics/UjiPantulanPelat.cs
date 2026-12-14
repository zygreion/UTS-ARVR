using TMPro;
using UnityEngine;

/// <summary>Measures the first rebound of one test sphere on two surfaces.</summary>
public sealed class UjiPantulanPelat : MonoBehaviour
{
    [SerializeField] Rigidbody bola;
    [SerializeField] SphereCollider bentukBola;
    [SerializeField] BoxCollider[] pelat;
    [SerializeField] TMP_Text[] hasil;
    [SerializeField] TMP_Text status;
    [SerializeField] float tinggiJatuh = 1f;
    [SerializeField] float jangkauan = 4f;

    const float ToleransiKontak = 0.025f;
    const float KecepatanTenang = 0.05f;
    const float WaktuTenang = 0.22f;

    enum Tahap { Diam, Angkat, Jatuh, Memantul, Mengendap }
    Tahap tahap;
    int indeks;
    float durasiTahap;
    float waktuKontakTenang;
    float puncak;
    float durasiAngkat;
    Vector3 posisiAwalAngkat;
    Vector3 posisiLepas;
    RigidbodyConstraints batasSimulasi;
    Camera kamera;
    public float? HasilA { get; private set; }
    public float? HasilB { get; private set; }
    public bool SedangMenguji => tahap != Tahap.Diam;

    void Start()
    {
        batasSimulasi = bola.constraints;
        kamera = Camera.main;
        ResetUji();
    }

    void Update()
    {
        if (kamera == null || (kamera.transform.position - transform.position).sqrMagnitude > jangkauan * jangkauan)
            return;

        if (Input.GetKeyDown(KeyCode.T)) JalankanUji();
        if (Input.GetKeyDown(KeyCode.Y)) ResetUji();
    }

    public void JalankanUji()
    {
        if (SedangMenguji) return;
        BersihkanHasil();
        AngkatBola(0);
    }

    public void ResetUji()
    {
        tahap = Tahap.Diam;
        BersihkanHasil();
        status.text = "T  Jalankan uji    •    Y  Reset";
        ParkirBola(0);
    }

    void BersihkanHasil()
    {
        HasilA = null;
        HasilB = null;
        hasil[0].text = "—";
        hasil[1].text = "—";
    }

    void AngkatBola(int pilihan)
    {
        indeks = pilihan;
        tahap = Tahap.Angkat;
        durasiTahap = 0f;
        posisiAwalAngkat = bola.position;
        posisiLepas = PosisiDiAtasPelat(pilihan, tinggiJatuh);
        float jarakMendatar = Vector2.Distance(
            new Vector2(posisiAwalAngkat.x, posisiAwalAngkat.z),
            new Vector2(posisiLepas.x, posisiLepas.z));
        durasiAngkat = jarakMendatar > 0.03f ? 1f : 0.55f;
        bola.isKinematic = true;
        // Pembatas gerak mendatar hanya berlaku saat fisika bola diukur.
        bola.constraints = batasSimulasi & ~(RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ);
        status.text = pilihan == 0 ? "Menyiapkan pelat A…" : "Memindahkan bola ke pelat B…";
    }

    void GerakkanBola()
    {
        float waktu = Mathf.Clamp01(durasiTahap / durasiAngkat);
        if (waktu < 1f)
        {
            // Naik dulu agar bola melewati tepi pelat saat berpindah.
            float naik = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.72f, waktu));
            float geser = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.30f, 1f, waktu));
            Vector3 posisi = Vector3.Lerp(posisiAwalAngkat, posisiLepas, geser);
            posisi.y = Mathf.Lerp(posisiAwalAngkat.y, posisiLepas.y, naik);
            bola.MovePosition(posisi);
            return;
        }

        bola.position = posisiLepas;
        bola.transform.position = posisiLepas;
        bola.constraints = batasSimulasi;
        bola.isKinematic = false;
        bola.velocity = Vector3.zero;
        bola.angularVelocity = Vector3.zero;
        bola.WakeUp();
        tahap = Tahap.Jatuh;
        durasiTahap = 0f;
        puncak = 0f;
        status.text = indeks == 0 ? "Mengukur pelat A…" : "Mengukur pelat B…";
    }

    void FixedUpdate()
    {
        if (tahap == Tahap.Diam) return;
        durasiTahap += Time.fixedDeltaTime;

        if (tahap == Tahap.Angkat)
        {
            GerakkanBola();
            return;
        }

        float tinggi = bola.position.y - pelat[indeks].bounds.max.y - JariJari;
        float kecepatan = bola.velocity.y;
        bool menyentuhDanTenang = Mathf.Abs(tinggi) < ToleransiKontak
            && Mathf.Abs(kecepatan) < KecepatanTenang;

        switch (tahap)
        {
            case Tahap.Jatuh:
                if (kecepatan > 0.02f)
                {
                    puncak = Mathf.Max(0f, tinggi);
                    tahap = Tahap.Memantul;
                }
                else if (durasiTahap >= 0.65f && menyentuhDanTenang)
                {
                    CatatPantulan(0f);
                }
                break;
            case Tahap.Memantul:
                puncak = Mathf.Max(puncak, tinggi);
                if (kecepatan <= 0f) CatatPantulan(puncak);
                break;
            case Tahap.Mengendap:
                TungguBolaTenang(menyentuhDanTenang);
                break;
        }

        // Cadangan jika permukaan gagal menangkap bola atau benda lain mengganggu uji.
        if (durasiTahap > 8f)
        {
            tahap = Tahap.Diam;
            ParkirBola(indeks);
            status.text = "Uji gagal terbaca. Tekan T untuk ulang.";
        }
    }

    void CatatPantulan(float tinggi)
    {
        hasil[indeks].text = (tinggi * 100f).ToString("F1") + " cm";
        if (indeks == 0) HasilA = tinggi;
        else HasilB = tinggi;

        tahap = Tahap.Mengendap;
        durasiTahap = 0f;
        waktuKontakTenang = 0f;
        status.text = "Menunggu bola kembali ke permukaan…";
    }

    void TungguBolaTenang(bool menyentuhDanTenang)
    {
        waktuKontakTenang = menyentuhDanTenang ? waktuKontakTenang + Time.fixedDeltaTime : 0f;
        if (waktuKontakTenang < WaktuTenang) return;

        if (indeks == 0)
        {
            AngkatBola(1);
            return;
        }

        tahap = Tahap.Diam;
        status.text = "Uji selesai    •    T  Ulang    •    Y  Reset";
    }

    void ParkirBola(int pilihan)
    {
        bola.isKinematic = true;
        Vector3 posisi = PosisiDiAtasPelat(pilihan, 0f);
        bola.position = posisi;
        bola.transform.position = posisi;
        bola.constraints = batasSimulasi;
    }

    Vector3 PosisiDiAtasPelat(int pilihan, float jarak)
    {
        Bounds batas = pelat[pilihan].bounds;
        return new Vector3(batas.center.x, batas.max.y + JariJari + jarak, batas.center.z);
    }

    float JariJari => bentukBola.radius * Mathf.Abs(bentukBola.transform.lossyScale.y);
}
