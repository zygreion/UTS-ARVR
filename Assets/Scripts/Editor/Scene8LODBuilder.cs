#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menyalin Lab_Utama menjadi Scene 8_LOD, menyiapkan prefab BendaLOD (LOD 0/1/2 + Culled),
/// lalu memasang objek Pengukur pada sayap timur galeri.
/// </summary>
public static class Scene8LODBuilder
{
    const string Sumber = "Assets/Scenes/Lab_Utama.unity";
    const string Tujuan = "Assets/Scenes/Scene 8_LOD.unity";
    const string FolderLod = "Assets/Experiments/LOD";
    const string PathPrefab = FolderLod + "/BendaLOD.prefab";

    [MenuItem("Tools/ARVR UAS/Build Scene 8 (LOD Terukur)")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Peringatan", "Matikan mode Play terlebih dahulu.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        GameObject prefab = PastikanPrefabBendaLOD();
        if (prefab == null)
        {
            Debug.LogError("Gagal menyiapkan prefab BendaLOD.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Tujuan) != null)
        {
            if (!EditorUtility.DisplayDialog("Timpa Scene 8_LOD?", "Scene 8_LOD sudah ada. Buat ulang dari Lab_Utama?", "Ya", "Batal"))
                return;
            AssetDatabase.DeleteAsset(Tujuan);
        }

        if (!AssetDatabase.CopyAsset(Sumber, Tujuan))
        {
            Debug.LogError("Gagal menyalin " + Sumber);
            return;
        }

        var scene = EditorSceneManager.OpenScene(Tujuan, OpenSceneMode.Single);

        // Hapus Pengukur lama jika ada
        GameObject lama = GameObject.Find("Pengukur");
        if (lama != null) Object.DestroyImmediate(lama);

        // Pasang objek Pengukur di sayap timur galeri (ruang kosong 16m, bebas tabrakan)
        GameObject pengukurObj = new GameObject("Pengukur");
        pengukurObj.transform.position = new Vector3(6.8f, 1.0f, -4.7f);
        pengukurObj.transform.rotation = Quaternion.identity;

        PengukurLOD pengukur = pengukurObj.AddComponent<PengukurLOD>();
        pengukur.prefabBenda = prefab;
        pengukur.bendaPerBaris = 10;
        pengukur.maksBaris = 12;
        pengukur.ukuranBenda = 0.20f;
        pengukur.jarakKolom = 0.38f;
        pengukur.jarakBaris = 1.35f;
        pengukur.tampilkanPanel = true;

        // Arahkan Main Camera ke jalur uji LOD di sayap timur galeri
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.transform.position = new Vector3(6.8f, 1.6f, -5.6f);
            mainCam.transform.rotation = Quaternion.Euler(6f, 0f, 0f);

            ViewerController vc = mainCam.GetComponent<ViewerController>();
            if (vc != null)
            {
                vc.boundaryMin = new Vector2(-8.5f, -8.2f);
                vc.boundaryMax = new Vector2(8.5f, 8.2f);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Scene 8_LOD siap. Tekan Play, lalu tekan + (atau 0 untuk 10 baris) dan L untuk membandingkan LOD.");
    }

    static GameObject PastikanPrefabBendaLOD()
    {
        GameObject sudahAda = AssetDatabase.LoadAssetAtPath<GameObject>(PathPrefab);
        if (sudahAda != null) return sudahAda;

        if (!AssetDatabase.IsValidFolder("Assets/Experiments"))
            AssetDatabase.CreateFolder("Assets", "Experiments");
        if (!AssetDatabase.IsValidFolder(FolderLod))
            AssetDatabase.CreateFolder("Assets/Experiments", "LOD");

        Material mat0 = BuatAtauMuatMaterial(FolderLod + "/Mat_LOD0_Bola.mat", new Color(0f, 0.72f, 0.66f));
        Material mat1 = BuatAtauMuatMaterial(FolderLod + "/Mat_LOD1_Kapsul.mat", new Color(0.94f, 0.66f, 0.13f));
        Material mat2 = BuatAtauMuatMaterial(FolderLod + "/Mat_LOD2_Kubus.mat", new Color(0.91f, 0.36f, 0.29f));

        GameObject root = new GameObject("BendaLOD");

        GameObject t0 = BuatAnakPrimitif(root.transform, "Tingkat0", PrimitiveType.Sphere, mat0);
        GameObject t1 = BuatAnakPrimitif(root.transform, "Tingkat1", PrimitiveType.Capsule, mat1);
        GameObject t2 = BuatAnakPrimitif(root.transform, "Tingkat2", PrimitiveType.Cube, mat2);

        LODGroup lodGroup = root.AddComponent<LODGroup>();
        LOD[] lods = new LOD[3];
        lods[0] = new LOD(0.50f, new Renderer[] { t0.GetComponent<Renderer>() });
        lods[1] = new LOD(0.20f, new Renderer[] { t1.GetComponent<Renderer>() });
        lods[2] = new LOD(0.05f, new Renderer[] { t2.GetComponent<Renderer>() });
        lodGroup.SetLODs(lods);
        lodGroup.RecalculateBounds();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PathPrefab);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    static GameObject BuatAnakPrimitif(Transform induk, string nama, PrimitiveType jenis, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(jenis);
        go.name = nama;
        go.transform.SetParent(induk, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Material BuatAtauMuatMaterial(string path, Color warna)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        Shader sh = Shader.Find("Standard");
        mat = new Material(sh) { color = warna, enableInstancing = true };
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
#endif
