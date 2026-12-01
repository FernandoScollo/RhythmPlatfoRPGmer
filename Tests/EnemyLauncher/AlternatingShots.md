# Alternating projectile channels — Play Mode checks

On MLRhythmProjectileAttack, Fire On A and Fire On B are independent switches.
The existing launcher scene object has both enabled; other existing components
retain A-only defaults unless configured. No extra enemy copies were created.

- A only: one shot per A activation, moves/homes only in B.
- B only: one shot per B activation, moves/homes only in A.
- Both: each event spawns its own opposite-channel shot. A and B shots coexist
  in the same pool, without changing previously spawned shots' channels/colors.
- Neither: no shots; patrol/chase remain operational.
- Initial colors: moving in A = orange; moving in B = cyan. Sprite and trail agree.
- Exhaust/reuse pool: recycled objects receive the new shot's color and movement
  channel. Pool remains capped; full pool skips shots.
- Paused shots still collide; lifetime remains 3 seconds of effective movement.
- Disable/re-enable: no duplicate subscriptions; death clears the pool.
- Boss regression: existing FireOnce(player) keeps configured movementOnB/color,
  and its C-driven cadence remains unchanged. Player shots are unaffected.

These are manual checks, not a record of executed Play Mode tests.
