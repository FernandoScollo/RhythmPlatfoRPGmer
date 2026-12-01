# Music Below audio integration

Scene: Level 1 Optimización de Sistemas 1.

## Setup and controls

`MLSceneAudio` on LevelManager configures the existing AudioSourceController before
Start. It reuses the Kicks, Snare and Rhytm C sources (and their spectrum components),
assigns Boom Platforms A / Bap Platforms B / Robo Boss Platform C, and adds base,
melee and projectile motif sources. Old Counting/Count to C/Others sources stop and
are excluded from the six-source transport; existing objects are not deleted.
All six are scheduled together with PlayScheduled, pitch 1 and loop enabled.
WAV headers verified: all six loop durations are exactly 252 seconds.

MLSceneAudio sets the C detector's DetectionEnabled flag from LevelManager combat
events. Outside combat, SoundON is false regardless of FFT buffers or volume.
Boss C and motifs keep running silently, never restarting on proximity/combat.
Motif volume is based on nearest living active enemy of each type, with fade.
Initial actors are discovered by components in this scene, including inactive Boss.
Dynamic spawning after Awake is not registered by this version.

Profiles: Assets/Sound/Audio Profiles/{Player,Melee,Projectile,Boss} Audio.asset.
Edit cue arrays, volume, pitch range, tonal flag and minimum interval there.
Trailing numeric suffixes were grouped as variations, including .34 (not renamed).
Guitar has E/B/A arrays (three clips each); cycles are per actor/cue, advancing only
when played. Each note avoids its previous variation. Tonal cues force pitch 1.
Guitar/bombo dash and air jump are marked tonal. Music never randomizes pitch.
Shared enemy alert uses Enemie_EnGuardia; shared shot uses Enemie_ProjectileShoot.
Melee landing provisionally uses Boss1_SaltoLand. Boss alert uses Appear and
preparation uses PrepareAttack. Empty cue arrays are intentionally silent.

PlayerSFXManager retains two footstep sources (normal plus Wood/Sand). Normal
variants now use Player_Step; footstepPitch is editable. Actions are separate.
Enemy animation event timestamps were preserved; empty function names now call
Footstep. Boss uses a new walking-only controller, NOT the old position-animation
controller. Existing enemy walking controllers were retained.

MLCharacterSFX and animation relays are installed at runtime by scene composition.
MLHealth.OnDying precedes OnDied cleanup. Fatal hits play death instead of hurt.
MLAudioPool has 32 bounded scene-owned voices; death may replace the oldest voice
when full. Voices are 2D with distance gain from the player (default audible radius
25); they are not tied to the dying actor. SFX route to existing Enemies/Actions
mixer groups. Base/motifs route to Music. Existing snapshots remain unchanged.

## Manual Play Mode checklist (pending)

1. Six sources scheduled together, pitch 1. Confirm no old music doubles playback.
2. Cross the 252-second loop boundary: motifs remain aligned to the base.
3. Approach multiple enemies of the same type: only one motif track, smooth gain.
   Approach both types: both tracks blend. Kill/disable them: motif fades out.
4. Before theft, C cannot activate platforms/shots. Collect instrument: C fades in;
   defeat Boss/escape/die: C detection stops immediately and audio fades out.
5. Inspect totalFqValues and threshold on A/B/C while new tracks play. Thresholds
   were preserved; tune by ear/observation if peaks differ from the old tracks.
6. Enemy walks: Footstep at existing event times; no footsteps during flight,
   stillness or attacks. Verify Boss PlaceHolder walking visual and both enemies.
7. Enter sight, remain visible, briefly hide: one alert per sustained encounter.
   Boss Appear once on BeginChase; preparation sounds once per preparation event.
8. Check enemy/Boss hurt, death, shots, charge, leap and landing. Death tail must
   finish after GameObject deactivates. Fatal hit must not also play hurt.
9. Player J repeatedly after cooldown: E -> B -> A -> E, random variant inside each
   note with pitch 1. Rejected J presses do not consume note or play sound.
10. Verify K, normal jump, air jump, landing, hurt and death. Ground jump must not
    play BomboJump. Normal/Wood/Sand footstep layering remains at most two voices.
11. Pause/reload scene, and disable/re-enable enemies: no duplicate subscriptions
    or leftover pools/music from the prior scene. Test AudioListener pause behavior
    with the project's pause menu if one is added (Time.timeScale alone does not
    pause Unity audio).

## Validation

AudioValidation.targets compiles runtime additions and existing melee editor code
against cached Unity references. Static scene IDs and profile GUID lengths checked.
Compilation succeeded with two existing CS0108 warnings. No audible/Play Mode QA
has been performed; volume balance, attack animation synchronization and thresholds
require the checks above in Unity.
