#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Menyalin Scene 1 (galeri) menjadi Scene 6, lalu menambahkan bola fisika.</summary>
public static class Scene6Builder
{
    const string Sumber = "Assets/Scenes/Scene 1_Fondasi Scene dan Jalur Input-Output.unity";
    const string Tujuan = "Assets/Scenes/Scene 6_Rendering dan Pemodelan Fisik.unity";

    [MenuItem("Tools/ARVR UAS/Build Scene 6 (Pemodelan Fisik)")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Peringatan", "Matikan mode Play terlebih dahulu.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Tujuan) != null)
        {
            if (!EditorUtility.DisplayDialog("Timpa Scene 6?", "Scene 6 sudah ada. Buat ulang?", "Ya", "Batal")) return;
            AssetDatabase.DeleteAsset(Tujuan);
        }

        if (!AssetDatabase.CopyAsset(Sumber, Tujuan))
        {
            Debug.LogError("Gagal menyalin " + Sumber);
            return;
        }

        var scene = EditorSceneManager.OpenScene(Tujuan, OpenSceneMode.Single);
        new GameObject("BolaFisik_Manager").AddComponent<BolaFisik>();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Scene 6 siap. Tekan Play.");
    }
}
#endif
