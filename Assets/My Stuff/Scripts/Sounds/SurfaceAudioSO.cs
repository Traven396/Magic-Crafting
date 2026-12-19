using UnityEngine;
[CreateAssetMenu(fileName = "SurfaceAudioSO", menuName = "ScriptableObjects/SurfaceAudioSO", order = 1)]
public class SurfaceAudioSO : ScriptableObject
{
    public AudioClip[] FootstepClips;
    public float VolumeRange = 0;
    public float PitchRange = 0;

    public AudioClip GetRandomClip()
    {
        if (FootstepClips.Length == 0)
        {
            Debug.LogWarning("No footstep clips assigned to SurfaceAudioSO: " + name);
            return null;
        }
        int randomIndex = Random.Range(0, FootstepClips.Length);
        return FootstepClips[randomIndex];
    }
}
