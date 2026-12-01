# Projectile launcher Enemy Enemy — Play Mode checks

Configured in Level 1 Optimización de Sistemas 1. Graphics and transform preserved.
Old EnemyDamage and SpikeTrap components are disabled, not deleted. Root collider is
now solid with a dynamic, rotation-locked Rigidbody2D and frictionless material.

Modules: MLEnemyVision (target, range, angle, occluders); MLEnemyMovement (terrain,
edge detection); MLEnemyAI (patrol distance/speed, chase speed, sight-loss delay);
MLContactDamage; MLRhythmProjectileAttack; MLEnemyDeath. Existing MLHealth,
MLEnemyHealthUI, ProjectilShooter, ProjectilePool and HomingProjectile are reused.

Inspector defaults: health 3, contact/projectile damage 1, vision 8 units / 120°,
patrol +/-3 world units from spawn, patrol speed 1.5, chase speed 2.5, sight memory
0.75 seconds, pool 10, projectile speed 5 and lifetime 3 effective movement seconds.
Patrol endpoints are derived from the spawn position; it does not jump/pathfind.

Manual checks (not yet executed):
1. Enemy patrols both ways, turns at boundaries/walls/edges, remains on solid terrain.
2. Player in front within range triggers chase; walls block vision. Losing sight
   returns to patrol after delay, without following the invisible player's new position.
3. Each A activation creates one shot, not a continuous stream. All shots stay still
   during A, home during B, and pause again on next A. C does not control this enemy.
4. Terrain/platform/player impact still works while a shot is paused. Active-motion
   lifetime expires after 3 seconds; full pool skips new shots instead of growing.
5. Contact removes 1 health, then respects player invulnerability while touching.
6. Three default player projectiles kill the enemy, hide its UI and clear its pool.
   LevelManager and Boss Ground must not change when this enemy dies.
7. Boss regression: C continuous fire and A projectile movement remain unchanged.
8. Inspect initial position, muzzle offset and vision gizmos in the actual level;
   tune speeds and patrol radius to fit nearby terrain and avoid spawn overlap.

Build succeeded with two pre-existing CS0108 warnings. Scene component IDs checked
for duplicates. No Unity Play Mode or visual validation claimed.
