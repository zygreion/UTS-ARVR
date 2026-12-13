using UnityEngine;

/// <summary>Sound; makin keras kenanya, makin keras suaranya.</summary>
public class BunyiBentur : MonoBehaviour
{
    public AudioSource audioSumber;

    void OnCollisionEnter(Collision tumbukan)
    {
        float laju = tumbukan.relativeVelocity.magnitude;
        if (audioSumber == null || laju < 0.5f) return;
        audioSumber.PlayOneShot(ProceduralAudio.GetFootstepClip(), Mathf.Clamp01(laju / 6f));
    }
}
