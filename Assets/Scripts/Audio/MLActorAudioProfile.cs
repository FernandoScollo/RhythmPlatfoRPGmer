using UnityEngine;
using UnityEngine.Audio;

[System.Serializable]
public class MLSoundCue
{
    public AudioClip[] clips;
    public AudioClip[] notesE, notesB, notesA;
    public bool tonal;
    [Range(0f, 1f)] public float volume = 0.7f;
    public Vector2 pitch = new Vector2(0.95f, 1.05f);
    [Min(0f)] public float minimumInterval = 0.06f;
}
[CreateAssetMenu(menuName = "Music Below/Actor Audio Profile")]
public class MLActorAudioProfile : ScriptableObject
{
    public AudioMixerGroup output;
    public MLSoundCue step, alert, hurt, death, shot, jump, land, charge, prepare;
    public MLSoundCue guitarDash, bomboDash, airJump;
}
