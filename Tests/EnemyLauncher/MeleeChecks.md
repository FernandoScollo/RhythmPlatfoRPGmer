# Melee Enemy checks

Scene: Level 1 Optimización de Sistemas 1; object `Melee Enemy ` (existing trailing
space preserved). Reuses health 3, contact damage 1, health UI, vision, movement,
AI and death cleanup. Removed only this object's ProjectilShooter and
MLRhythmProjectileAttack component records; launcher enemy and Boss unchanged.

New MLRhythmAttackGate has independent Attack On A / Attack On B checkboxes.
Both are enabled on this scene enemy. With neither selected, Inspector warns and
the enemy patrols/chases without initiating attacks. MLEnemyMeleeAttack exposes
range, preparation, charge speed/duration, jump speeds, recovery and combo cooldown.

Manual Play Mode cases (pending):
- Patrol and sight-based pursuit work. In range, prepare then wait for a NEW beat.
- A only: B cannot launch either hit. B only: A cannot launch either hit.
- Both: next A OR B launches the prepared charge; a later beat launches the jump.
- Simultaneous A/B is one permission. Beats during preparation, charge, jump and
  recovery are discarded, never replayed as a burst. Already-active platforms do
  not count as a new activation.
- Player leaving sight/range while waiting cancels the attack. Jump rechecks ground,
  reachable floor and body trajectory. Failed checks return to pursuit after cooldown.
- Charge direction and jump trajectory do not home mid-attack. Changing rhythm
  during charge/flight does not stop it. AI does not overwrite attack velocity.
- Kill during any state: no later attack, movement or projectile; UI disappears.
- Contact respects MLHealth invulnerability; no second attack damage is stacked.
- Launcher still shoots on A and moves shots on B; Boss keeps its prior rhythm rules.

Runtime and custom Inspector compiled with MeleeValidation.targets against Unity
cached references; two existing CS0108 warnings. No interactive runtime verification.
