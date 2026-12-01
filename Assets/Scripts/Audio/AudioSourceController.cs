using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class AudioSourceController : MonoBehaviour
{
    public AudioSource[] sourceMusic;
    public AudioMixer mixer;
    public string specialMixerChanel;

    private void Start()
    {
        MuteSelectedChannels(specialMixerChanel);
        StartCoroutine(PlayAfterTime(1f));

    }

    private void OnEnable()
    {
       // StartCoroutine(PlayMusicSources());
    }
    public IEnumerator PlayMusicSources()
    {
        double start = AudioSettings.dspTime + 0.2;
        for (int i=0; i< sourceMusic.Length; i++)
        {
            if (sourceMusic[i] == null || sourceMusic[i].clip == null) continue;
            sourceMusic[i].Stop();
            sourceMusic[i].playOnAwake = false;
            sourceMusic[i].pitch = 1f;
            sourceMusic[i].loop = true;
            sourceMusic[i].timeSamples = 0;
            sourceMusic[i].PlayScheduled(start);
        }
        yield return null;
    }
    public IEnumerator PlayAfterTime(float time)
    {
        yield return new WaitForSeconds(time);
        StartCoroutine(PlayMusicSources());
    }
    void MuteSelectedChannels(string channelToMute)
    {
        float startVolume = Mathf.Log10(0.0001f) * 20;
        if (mixer != null && !string.IsNullOrEmpty(channelToMute)) mixer.SetFloat(channelToMute, startVolume);
    }
}
