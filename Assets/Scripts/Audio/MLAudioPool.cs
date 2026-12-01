using UnityEngine;
using UnityEngine.Audio;

public class MLAudioPool : MonoBehaviour
{
    public static MLAudioPool Instance { get; private set; }
    public Transform listener;
    [SerializeField, Min(1)] private int capacity = 32;
    [SerializeField, Min(0.1f)] private float audibleDistance = 25f;
    private AudioSource[] voices;
    private double[] until;
    private void Awake()
    {
        Instance = this;
        voices = new AudioSource[Mathf.Max(1, capacity)]; until = new double[voices.Length];
        for (int i = 0; i < voices.Length; i++)
        {
            var go = new GameObject("SFX Voice " + i); go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>(); source.playOnAwake = false;
            source.spatialBlend = 0f; source.dopplerLevel = 0f; voices[i] = source;
        }
    }
    public bool Play(AudioClip clip, Vector3 position, AudioMixerGroup output, float volume, float pitch, bool important, bool player)
    {
        if (clip == null) return false;
        float gain = player || listener == null ? 1f : Mathf.Clamp01(1f - Vector2.Distance(listener.position, position) / Mathf.Max(0.1f, audibleDistance));
        if (gain <= 0f) return false;
        int slot = -1;
        for (int i = 0; i < voices.Length; i++) if (AudioSettings.dspTime >= until[i]) { slot = i; break; }
        if (slot < 0 && !important) return false;
        if (slot < 0) { slot = 0; for (int i = 1; i < voices.Length; i++) if (until[i] < until[slot]) slot = i; }
        var source = voices[slot]; source.Stop(); source.clip = clip;
        source.outputAudioMixerGroup = output; source.pitch = Mathf.Clamp(pitch, 0.1f, 3f);
        source.volume = volume * gain; source.Play();
        until[slot] = AudioSettings.dspTime + clip.length / source.pitch;
        return true;
    }
    private void OnDestroy() { if (Instance == this) Instance = null; }
}
