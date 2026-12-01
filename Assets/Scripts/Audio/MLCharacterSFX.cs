using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class MLCharacterSFX : MonoBehaviour
{
    public MLActorAudioProfile profile;
    private sealed class State { public int note; public AudioClip previous; public AudioClip[] previousNotes = new AudioClip[3]; public float ready; }
    private readonly Dictionary<MLSoundCue, State> states = new Dictionary<MLSoundCue, State>();
    private readonly List<System.Action> unsubscribe = new List<System.Action>();
    private MLHealth health;
    private Rigidbody2D body;
    private Collider2D shape;
    private bool player;
    private void Awake()
    {
        health = GetComponent<MLHealth>(); body = GetComponent<Rigidbody2D>(); shape = GetComponent<Collider2D>();
        player = GetComponent<MLPlayerMovement>() != null;
    }
    private void Bind(UnityEvent e, UnityAction callback)
    { e.AddListener(callback); unsubscribe.Add(() => e.RemoveListener(callback)); }
    private void OnEnable()
    {
        if (health != null)
        {
            health.OnDamaged.AddListener(Hurt); unsubscribe.Add(() => health.OnDamaged.RemoveListener(Hurt));
            Bind(health.OnDying, Death);
        }
        var ai = GetComponent<MLEnemyAI>(); if (ai != null) Bind(ai.OnAlerted, Alert);
        var boss = GetComponent<BossChaseAI>();
        if (boss != null)
        {
            Bind(boss.OnChaseStarted, Alert); Bind(boss.OnChargePreparing, Prepare); Bind(boss.OnStompPreparing, Prepare);
            Bind(boss.OnChargeStarted, Charge); Bind(boss.OnStompStarted, Jump); Bind(boss.OnStompLanded, Land);
        }
        var melee = GetComponent<MLEnemyMeleeAttack>();
        if (melee != null) { Bind(melee.OnChargeStarted, Charge); Bind(melee.OnJumpStarted, Jump); Bind(melee.OnLanded, Land); }
        var shooter = GetComponent<ProjectilShooter>(); if (shooter != null) Bind(shooter.OnShot, Shot);
        var guitar = GetComponent<PlayerDashSkill>(); if (guitar != null) Bind(guitar.OnDashStarted, Guitar);
        var bombo = GetComponent<PlayerBomboDashSkill>(); if (bombo != null) Bind(bombo.OnDashStarted, Bombo);
        var jump = GetComponent<PlayerBomboJumpSkill>();
        if (jump != null) { Bind(jump.OnGroundJump, Jump); Bind(jump.OnAirJump, AirJump); Bind(jump.OnLanded, Land); }
    }
    private void OnDisable() { foreach (var action in unsubscribe) action(); unsubscribe.Clear(); }
    private void Play(MLSoundCue cue, bool important = false)
    {
        if (cue == null || profile == null || MLAudioPool.Instance == null) return;
        if (!states.TryGetValue(cue, out State state)) states[cue] = state = new State();
        if (!important && Time.time < state.ready) return;
        bool cycle = cue.notesE != null && cue.notesE.Length > 0;
        var clips = cycle ? (state.note == 0 ? cue.notesE : state.note == 1 ? cue.notesB : cue.notesA) : cue.clips;
        if (clips == null) return;
        AudioClip previous = cycle ? state.previousNotes[state.note] : state.previous;
        var choices = new List<AudioClip>();
        foreach (var clip in clips) if (clip != null && clip != previous) choices.Add(clip);
        if (choices.Count == 0) foreach (var clip in clips) if (clip != null) choices.Add(clip);
        if (choices.Count == 0) return;
        AudioClip selected = choices[Random.Range(0, choices.Count)];
        float pitch = cue.tonal || cycle ? 1f : Random.Range(Mathf.Min(cue.pitch.x, cue.pitch.y), Mathf.Max(cue.pitch.x, cue.pitch.y));
        if (!MLAudioPool.Instance.Play(selected, transform.position, profile.output, cue.volume, pitch, important, player)) return;
        state.previous = selected; state.ready = Time.time + cue.minimumInterval;
        if (cycle) { state.previousNotes[state.note] = selected; state.note = (state.note + 1) % 3; }
    }
    public void Footstep()
    {
        if (!isActiveAndEnabled || player || profile == null || body == null || shape == null ||
            (health != null && health.IsDead) || Mathf.Abs(body.velocity.x) < 0.1f || Mathf.Abs(body.velocity.y) > 0.2f) return;
        var melee = GetComponent<MLEnemyMeleeAttack>(); var boss = GetComponent<BossChaseAI>();
        if ((melee != null && melee.IsBusy) || (boss != null && boss.CurrentState != BossChaseAI.ChaseState.Chase)) return;
        foreach (var hit in Physics2D.RaycastAll(new Vector2(shape.bounds.center.x, shape.bounds.min.y + 0.05f), Vector2.down, 0.2f, 1984))
            if (!hit.collider.isTrigger && !hit.transform.IsChildOf(transform)) { Play(profile.step); return; }
    }
    private void Hurt(float amount) { if (profile != null && health.CurrentHealth > 0f) Play(profile.hurt); }
    private void Death() { if (profile != null) Play(profile.death, true); }
    private void Alert() { if (profile != null) Play(profile.alert); }
    private void Prepare() { if (profile != null) Play(profile.prepare); }
    private void Charge() { if (profile != null) Play(profile.charge); }
    private void Jump() { if (profile != null) Play(profile.jump); }
    private void Land() { if (profile != null) Play(profile.land); }
    private void Shot() { if (profile != null) Play(profile.shot); }
    private void Guitar() { if (profile != null) Play(profile.guitarDash); }
    private void Bombo() { if (profile != null) Play(profile.bomboDash); }
    private void AirJump() { if (profile != null) Play(profile.airJump); }
}
