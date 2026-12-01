using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// Scene composition: configure the existing AudioSourceController before its Start.
[DefaultExecutionOrder(-150)]
public class MLSceneAudio : MonoBehaviour
{
    public GameObject player;
    public LevelManager level;
    public AudioClip baseTrack, trackA, trackB, trackC, meleeMotif, projectileMotif;
    public AudioMixerGroup musicOutput;
    public MLActorAudioProfile playerProfile, meleeProfile, projectileProfile, bossProfile;
    [Min(0f)] public float nearDistance = 3f;
    [Min(0.1f)] public float farDistance = 18f;
    [Min(0.01f)] public float fadeSeconds = 0.5f;
    [Range(0f, 1f)] public float motifVolume = 0.65f;
    private AudioSource bossSource, meleeSource, projectileSource;
    private RhythmPlatformController rhythm;
    private readonly List<MLHealth> melees = new List<MLHealth>();
    private readonly List<MLHealth> launchers = new List<MLHealth>();
    private bool combat;
    private void Start()
    {
        if (level != null && level.CurrentState == LevelManager.LevelState.Chase) Begin();
        var clips = new[] { baseTrack, trackA, trackB, trackC, meleeMotif, projectileMotif };
        foreach (var clip in clips)
            if (clip == null || baseTrack == null || Mathf.Abs(clip.length - baseTrack.length) > 0.01f)
                Debug.LogError("All six Robo tracks must be assigned and have equal loop durations.", this);
    }
    private AudioSource NewSource(string label, AudioClip clip)
    {
        var go = new GameObject(label); go.transform.SetParent(transform, false);
        var source = go.AddComponent<AudioSource>(); source.playOnAwake = false; source.clip = clip;
        source.loop = true; source.pitch = 1f; source.spatialBlend = 0f; source.outputAudioMixerGroup = musicOutput;
        source.priority = 0; return source;
    }
    private void Awake()
    {
        var pool = gameObject.AddComponent<MLAudioPool>(); pool.listener = player != null ? player.transform : null;
        rhythm = FindObjectOfType<RhythmPlatformController>();
        if (rhythm == null) { Debug.LogError("MLSceneAudio requires RhythmPlatformController.", this); return; }
        var controller = rhythm.GetComponentInChildren<AudioSourceController>(true);
        if (controller == null) { Debug.LogError("Missing AudioSourceController below rhythm controller.", this); return; }
        if (controller.sourceMusic != null) foreach (var old in controller.sourceMusic)
            if (old != null) { old.Stop(); old.playOnAwake = false; }
        AudioSource a = rhythm.kick.GetComponent<AudioSource>(), b = rhythm.snare.GetComponent<AudioSource>();
        bossSource = rhythm.channelC.GetComponent<AudioSource>();
        a.clip = trackA; b.clip = trackB; bossSource.clip = trackC;
        a.pitch = b.pitch = bossSource.pitch = 1f;
        a.volume = b.volume = 1f; bossSource.volume = 0f;
        a.priority = b.priority = bossSource.priority = 0;
        rhythm.channelC.DetectionEnabled = false;
        meleeSource = NewSource("Melee Motif", meleeMotif); meleeSource.volume = 0f;
        projectileSource = NewSource("Projectile Motif", projectileMotif); projectileSource.volume = 0f;
        controller.sourceMusic = new[] { a, b, bossSource, NewSource("Robo Base", baseTrack), meleeSource, projectileSource };
        // Enumerate only this scene, including the inactive Boss. No enemy-name dependencies.
        foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var health in root.GetComponentsInChildren<MLHealth>(true))
            {
                var go = health.gameObject;
                MLActorAudioProfile profile = null;
                if (go == player) profile = playerProfile;
                else if (go.GetComponent<BossChaseAI>() != null) profile = bossProfile;
                else if (go.GetComponent<MLEnemyMeleeAttack>() != null) { profile = meleeProfile; melees.Add(health); }
                else if (go.GetComponent<MLRhythmProjectileAttack>() != null) { profile = projectileProfile; launchers.Add(health); }
                if (profile == null) continue;
                var audio = go.GetComponent<MLCharacterSFX>();
                if (audio == null) audio = go.AddComponent<MLCharacterSFX>();
                audio.profile = profile;
                if (go != player) foreach (var animator in go.GetComponentsInChildren<Animator>(true))
                    if (animator.GetComponent<MLEnemyAnimationEvents>() == null) animator.gameObject.AddComponent<MLEnemyAnimationEvents>();
            }
    }
    private void OnEnable()
    {
        if (level == null) return;
        level.OnChaseStarted.AddListener(Begin); level.OnLevelCompleted.AddListener(End); level.OnLevelFailed.AddListener(End);
    }
    private void Begin() { combat = true; if (rhythm != null) rhythm.channelC.DetectionEnabled = true; }
    private void End() { combat = false; if (rhythm != null) rhythm.channelC.DetectionEnabled = false; }
    private float Gain(List<MLHealth> enemies)
    {
        if (player == null || !player.activeInHierarchy) return 0f;
        var health = player.GetComponent<MLHealth>(); if (health != null && health.IsDead) return 0f;
        float nearest = farDistance;
        foreach (var enemy in enemies) if (enemy != null && enemy.isActiveAndEnabled && !enemy.IsDead)
            nearest = Mathf.Min(nearest, Vector2.Distance(player.transform.position, enemy.transform.position));
        return (1f - Mathf.InverseLerp(nearDistance, Mathf.Max(nearDistance + 0.1f, farDistance), nearest)) * motifVolume;
    }
    private void Update()
    {
        float step = Time.deltaTime / Mathf.Max(0.01f, fadeSeconds);
        if (bossSource != null) bossSource.volume = Mathf.MoveTowards(bossSource.volume, combat ? 1f : 0f, step);
        if (meleeSource != null) meleeSource.volume = Mathf.MoveTowards(meleeSource.volume, Gain(melees), step);
        if (projectileSource != null) projectileSource.volume = Mathf.MoveTowards(projectileSource.volume, Gain(launchers), step);
    }
    private void OnDisable()
    {
        if (level != null) { level.OnChaseStarted.RemoveListener(Begin); level.OnLevelCompleted.RemoveListener(End); level.OnLevelFailed.RemoveListener(End); }
        End();
        if (bossSource != null) bossSource.volume = 0f;
        if (meleeSource != null) meleeSource.volume = 0f;
        if (projectileSource != null) projectileSource.volume = 0f;
    }
}
