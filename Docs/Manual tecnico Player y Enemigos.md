# Manual técnico de Player y Enemigos

Music Below · Unity 2021.3.6f1 · Revisión del 16 de noviembre de 2026

Esta guía explica cómo montar y ajustar los sistemas actuales del jugador, los enemigos y el Boss. Está basada en los scripts y prefabs guardados del proyecto. El punto de partida recomendado es duplicar los prefabs modernos y conservar sus referencias; las clases compartidas permiten variar estadísticas, ataques, ritmo y sonido sin copiar la lógica.

Escena de referencia: `Assets/Scenes/Levels/Level 1 Optimización de Sistemas 1.unity`.

El documento cubre los componentes de gameplay de Player y Enemigos y sus dependencias de vida, UI, coleccionables, ritmo y audio. No es un catálogo de todos los scripts de cámara, iluminación, herramientas de editor ni pruebas del repositorio. Los componentes antiguos relacionados se identifican en el apéndice para evitar confusiones.

Los valores indicados como predeterminados pertenecen al código; una instancia o prefab puede sobrescribirlos. Los valores identificados como guardados en un prefab sí corresponden al archivo revisado. La revisión es estática: no reemplaza una prueba de juego, audición ni ajuste de balance en Unity.

## Cómo consultar la guía

- Player: montaje, movimiento, estadísticas, skills, proyectiles, UI y sonidos.
- Enemigos: prefabs, visión, patrulla, melee, disparos, Boss y trampas.
- Sistemas compartidos: vida, ritmo, audio, snapshots y flujo del nivel.
- Referencia final: eventos, recetas de configuración y diagnóstico.

Las rutas se expresan desde la raíz del proyecto. Para localizar una clase, buscar su nombre en Project; el nombre del archivo coincide con la clase, salvo los tipos auxiliares indicados. Las referencias de escena deben asignarse a instancias de esa escena, no a objetos de otra escena ni al archivo del prefab.

<!-- page -->
# Player
## Prefabs y montaje inicial

`Assets/Prefabs/Characters/MLPlayer 1.prefab` es el punto de partida del jugador actual. Incluye MLPlayerMovement, MLPlayerStats, MLHealth, MLPlayerKnockback, los tres componentes de skills, PlayerSkillProjectileEmitter, MLPlayerAnimator y PlayerSFXManager.

`Assets/Prefabs/Characters/Main Character.prefab` corresponde a la parte visual del personaje y contiene PlayerAnimationEvents. No sustituye por sí solo al prefab completo de gameplay. `Assets/Prefabs/Player.prefab` conserva PlayerMovement, el controlador antiguo.

Para agregar el jugador a una escena:

1. Arrastrar MLPlayer 1 a la escena y conservar un único jugador principal con tag Player.
2. Verificar Rigidbody2D, BoxCollider2D, bloqueo de rotación y material sin fricción. El collider del cuerpo debe ser sólido.
3. Revisar Ground Layer y Wall Layer de MLPlayerMovement. El suelo necesita colliders y un layer incluido en las consultas físicas.
4. Conservar el Animator y las referencias de MLPlayerAnimator a los skills. Comprobar que PlayerAnimationEvents esté en el mismo GameObject que recibe los Animation Events del Animator.
5. Asignar este jugador en LevelManager, MLSceneAudio y las UI. Colocar el controlador rítmico si se usan plataformas o enemigos sincronizados.

El prefab no contiene todo el nivel: la UI del Canvas, el LevelManager y los servicios musicales son dependencias de escena. El pool de proyectiles y parte del audio se construyen al ejecutar.

## Reglas de edición

Modificar el prefab cambia futuras instancias; modificar una instancia crea overrides. Usar Apply solamente si el cambio debe afectar al prefab. No activar el controlador antiguo PlayerMovement junto a MLPlayerMovement: ambos intentarían controlar el mismo cuerpo.

Los tags Wood y Sand identifican superficies para pasos. Los layers siguen resolviendo física y detección de suelo. Cambiar un layer exige revisar las máscaras; cambiar un tag no agrega automáticamente un collider a Ground.

<!-- page -->
# Player movimiento y estadísticas

Carpeta: `Assets/Scripts/Player/`.

## MLPlayerStats

Centraliza velocidad, fuerza y gravedad del salto, cantidad de saltos, fuerza del salto bombo, fuerzas horizontal y vertical de cada dash, duración, frenado, cooldowns y los tres daños de proyectil. Montarlo en la raíz del jugador junto al movimiento y los skills.

Editar Move Speed para velocidad máxima; Jump Force y Jump Gravity para el salto normal; Max Jumps para la cantidad total, incluido el salto desde el piso. Max Jumps = 2 permite doble salto. Bombo Jump Force regula los impulsos aéreos. Los cooldowns predeterminados de guitarra y bombo son independientes y duran 2 segundos.

`ApplyModifiers(...)` suma modificadores y notifica `OnStatsChanged`. Usarlo desde recompensas o mejoras; los valores negativos reducen estadísticas dentro de los límites de validación. Los daños se consultan mediante GuitarProjectileDamage, BomboDashProjectileDamage y AirJumpProjectileDamage.

## MLPlayerMovement

Lee el movimiento horizontal, orienta al jugador y controla aceleración, frenado, giro, suelo y paredes. Consume las estadísticas si existe MLPlayerStats; conserva valores de respaldo para configuraciones sin ese componente. El salto se solicita desde PlayerBomboJumpSkill.

Acceleration, braking y turn acceleration ajustan la respuesta; Fall Gravity Multiplier acelera la caída. Ground Layer, Wall Layer, distancia de comprobación y normal mínima determinan qué superficies cuentan como suelo. El estado IsMoving depende del desplazamiento efectivo, evitando la animación de caminar contra una pared.

Expone IsGrounded, HorizontalInput, IsDashActive, IsKnockbackActive e IsPlatformFrozen. `GetGroundCollider()` permite identificar la superficie. `SetDashActive(...)` cede o recupera el control durante un dash.

## MLPlayerKnockback

Requiere Rigidbody2D. `ApplyKnockback(velocity, duration)` aplica una velocidad durante un intervalo y cancela dashes. No descuenta vida: el atacante resuelve el daño antes de pedir el impulso. Rechaza la acción si el jugador está muerto o congelado. Emite OnKnockbackStarted y OnKnockbackFinished; `Cancel()` termina el efecto.

<!-- page -->
# Player skills y animación

## PlayerDashSkill y PlayerBomboDashSkill

Carpeta: `Assets/Scripts/Player/`. La guitarra usa J, fijada actualmente en el código. El bombo usa K como tecla predeterminada, editable en dashKey. Cada componente lee su bloque de MLPlayerStats y controla su propio cooldown.

`TryDash()` inicia el ataque si está permitido. La dirección horizontal se toma de localScale.x al comenzar. El otro dash puede interrumpirse inmediatamente: guitarra → bombo y bombo → guitarra están permitidos si el siguiente skill está listo. Cancelar un dash no devuelve su cooldown. No se puede iniciar durante knockback, congelamiento, muerte o pausa.

OnDashStarted y OnDashFinished permiten conectar presentación y proyectiles. DashDirection conserva la dirección elegida; CooldownRemaining y CooldownProgress alimentan la UI. `CancelDash()` interrumpe la ejecución y libera el movimiento.

## PlayerBomboJumpSkill

Gestiona el salto normal y los saltos adicionales; Space es la tecla predeterminada. Lee MaxJumps, JumpForce y BomboJumpForce. Al aterrizar recupera los saltos. Si el jugador sale de un borde, ya consume el salto correspondiente al suelo: no obtiene un salto terrestre extra en el aire.

OnGroundJump identifica el salto normal; OnAirJump identifica cada salto adicional; OnLanded avisa del aterrizaje. El proyectil hacia abajo y el sonido bombo se vinculan a OnAirJump. RemainingJumps permite consultar los saltos disponibles. Para triple salto, aumentar MaxJumps a 3: los saltos aéreos comparten el comportamiento actual.

## MLPlayerAnimator

Archivo: `Assets/Scripts/Controllers 1/MLPlayerAnimator.cs`. Conectar Animator, Player Movement y los tres skills. Los nombres configurados deben existir en el Animator Controller: Idle, Walk, Jump, AirJump, Land, GuitarDash, GuitarDashLand, BomboDash, BomboDashLand y Bombo Jump son los nombres de respaldo del código.

Escucha los eventos de salto y dash, resuelve transiciones y congela la animación durante el aplastamiento rítmico. Ajustar transitionDuration y landTransitionDuration para suavizar cambios. No usar una animación que traslade la raíz física si se espera que el Rigidbody2D gobierne el movimiento.

<!-- page -->
# Player proyectiles y barras

## PlayerSkillProjectileEmitter

Archivo en `Assets/Scripts/Player/`. Montarlo junto a los skills y MLPlayerStats. Se suscribe a los dashes exitosos y a OnAirJump. Guitarra y bombo disparan horizontalmente al lado contrario de DashDirection; el salto aéreo dispara hacia abajo desde la zona inferior del collider. El salto normal no dispara.

Configurar tamaño del pool, velocidad, duración, radio, sprite y máscaras de objetivos y terreno. Los valores de respaldo son 16 proyectiles, 10 unidades por segundo y 3 segundos de vida. El daño lo aporta MLPlayerStats, separado por skill. Revisar que las máscaras alcancen Enemy, BossBody, Ground, Walls y plataformas rítmicas según corresponda.

El emisor verifica el trayecto desde el cuerpo al punto de salida para no crear disparos al otro lado de una pared. El pool es limitado: si no hay una unidad libre, omite ese disparo. Al morir o deshabilitarse el jugador limpia sus disparos.

## PlayerSkillProjectile

Unidad interna del pool, creada por el emisor. Avanza en línea recta y comprueba impactos mediante consultas físicas; no depende de las ventanas A/B. Aplica daño a MLHealth en la máscara de objetivos y vuelve al pool al impactar terreno, objetivo o agotar su tiempo. El tiempo usa el reloj del juego: una pausa con timeScale = 0 lo detiene.

No necesita arrastrarse un prefab FireBall o Arrow enemie: esos pertenecen al sistema antiguo. Para variar el aspecto, modificar el emisor y su configuración visual.

## MLPlayerSkillUI y MLHealthBar

MLPlayerSkillUI se ubica en el Canvas. Asignar el jugador y las Images superiores de bombo y guitarra. Top UI debe superponerse a Botton UI como relleno horizontal. Cada barra muestra su cooldown independiente y vuelve a llenarse; el script puede construir UI de respaldo si faltan referencias.

MLHealthBar, en `Assets/Scripts/Health/`, escucha MLHealth y actualiza las Images de vida total y actual. Asignar explícitamente playerHealth y las imágenes. La muerte vacía la barra; la UI no aplica daño ni decide si se puede usar un skill.

<!-- page -->
# Player sonidos y coleccionables

## PlayerSFXManager y PlayerAnimationEvents

Ambos están en `Assets/Scripts/Player/`. PlayerSFXManager reproduce pasos normales y, cuando corresponde, una capa Wood o Sand. Usa como máximo dos fuentes simultáneas para pasos, creadas como hijos del jugador: Normal Footsteps y Surface Footsteps.

Configurar las listas de clips y sus rangos de pitch. En el clip de caminar agregar Animation Events que llamen a `Footstep()` en el instante del contacto del pie. PlayerAnimationEvents debe estar en el GameObject del Animator y apuntar al PlayerSFXManager del padre. El manager comprueba suelo, movimiento y estado del jugador antes de sonar.

Los sonidos de salto y dashes no se disparan desde esos eventos de pasos. Los maneja MLCharacterSFX al recibir eventos de los skills, usando Player Audio y el pool global. Se explica su ubicación y el ciclo E → B → A en el capítulo de audio.

## InstrumentsCollectible

Archivo en `Assets/Scripts/Collectibles/`. Prefab: `Assets/Prefabs/Collectibles/IntrumentCollectible.prefab`; conservar la escritura real al buscarlo. Fuerza su BoxCollider2D a trigger y busca MLPlayerStats en el objeto que entra o sus padres.

Configurar modificadores positivos o negativos de movimiento, salto, dash y daño de proyectiles. Aplica los cambios, emite OnCollected y desactiva el objeto. LevelManager escucha ese evento para activar el Boss. El Inspector actual no ofrece todos los parámetros de ApplyModifiers: por ejemplo, no expone modificadores de MaxJumps ni de cooldown. Su indicador IsCollected no se reinicia simplemente reactivando el objeto.

## Currency y UICurrencyManager

Currency define amount y emite CurrencyTouched al entrar un collider. UICurrencyManager valida que pertenece al jugador, suma totalCurrency, actualiza un TMP_Text y llama a Collect para desactivar la moneda. Al morir el jugador vuelve a cero. No hay guardado persistente.

Prefabs Currency y Currency 1 en `Assets/Prefabs/Collectibles/`: revisar amount y collider trigger. HealthCollectible, en esa misma carpeta, usa healthValue y cura MLHealth cuando el collider entrante tiene tag Player; incluye compatibilidad con Health antiguo y se consume al curar.

<!-- page -->
# Enemigos
## Prefabs y composición

`Assets/Prefabs/Enemies/Melee Enemy .prefab` incluye un espacio antes de la extensión. Contiene MLHealth, MLEnemyVision, MLEnemyMovement, MLEnemyAI, MLContactDamage, MLEnemyDeath, MLEnemyHealthUI, MLRhythmAttackGate y MLEnemyMeleeAttack.

`Assets/Prefabs/Enemies/Projectile launcher Enemy Enemy.prefab` comparte visión, movimiento, IA, daño, muerte y barra. Agrega ProjectilShooter y MLRhythmProjectileAttack en lugar del ataque melee.

Los dos prefabs conservan EnemyDamage y SpikeTrap deshabilitados de su origen visual. Mantenerlos apagados para evitar daño duplicado o animación de trampa. Ambos tienen 3 de vida, invulnerabilidad 0, daño de contacto 1, patrolDistance 3, patrolSpeed 1.5 y chaseSpeed 2.5 guardados.

El prefab melee tiene Attack On A y Attack On B activados. El lanzador tiene Fire On A activo y Fire On B apagado, con Event Driven habilitado. Una instancia de escena puede sobrescribir estos valores.

## Cómo agregar una variante

1. Crear una Prefab Variant del enemigo apropiado y colocarla sobre terreno válido.
2. Mantener Rigidbody2D y collider sólido del cuerpo; revisar material sin fricción y rotación bloqueada.
3. Asignar el objetivo en visión y disparo, y el RhythmPlatformController de la escena donde corresponda. El lanzador necesita target explícito; no lo busca por tag. Algunas referencias al controlador rítmico sí se resuelven automáticamente.
4. Ajustar vida, velocidad, alcance de visión y selección rítmica; después ajustar el ataque.
5. Revisar Animator y eventos Footstep. MLSceneAudio agrega el audio a los actores que encuentra al iniciar la escena.

La arquitectura separa percepción, locomoción, decisión, ataque, daño y presentación. Para un enemigo sin proyectiles no hace falta ProjectilShooter. Para uno que solamente dispare no hace falta MLEnemyMeleeAttack.

<!-- page -->
# Enemigos visión y movimiento

Clases de esta página: `Assets/Scripts/Enemies/`.

## MLEnemyVision

Define objetivo, distancia, ángulo y máscara de obstáculos. Usa la orientación de localScale.x para decidir hacia dónde mira y comprueba la línea de visión hacia el jugador. Sus gizmos ayudan a ajustar el campo visual.

Configurar target y la máscara de bloqueo de acuerdo con el escenario. Si una plataforma debe tapar la visión, debe estar incluida; si debe ser visualmente irrelevante, excluirla. Una máscara de visión distinta de la máscara de movimiento es válida. Un jugador muerto no es un objetivo visible.

## MLEnemyMovement

Controla el Rigidbody2D y BoxCollider2D, comprueba suelo, paredes y bordes, y orienta al enemigo. `Move(...)` intenta avanzar; `StopHorizontal()` frena; `FaceTarget(...)` orienta; IsGrounded indica apoyo. Ajustar máscara de terreno y distancia de sondeo del borde antes de aumentar la velocidad.

`TryJumpAt(...)` calcula un salto balístico y comprueba su arco y la zona de llegada. Se reutiliza para el salto ofensivo. No es un sistema de navegación general: no busca automáticamente rutas complejas entre pisos ni atraviesa un laberinto de plataformas.

## MLEnemyAI

Alterna patrulla y persecución usando visión y movimiento. patrolDistance delimita la patrulla alrededor de la posición inicial; patrolSpeed y chaseSpeed separan velocidades; loseSightTime da memoria breve de la última detección.

Si existe MLEnemyMeleeAttack, la IA cede el control mientras está ocupado. OnAlerted informa la detección para audio y presentación. Evitar otro componente que escriba simultáneamente la velocidad del mismo Rigidbody2D.

## MLContactDamage y MLEnemyDeath

MLContactDamage aplica damage al jugador por contacto de trigger o colisión, incluso en Stay. Reconoce al Player por MLPlayerMovement y usa MLHealth; la invulnerabilidad del receptor evita que cada frame quite vida. No agrega knockback por sí solo.

MLEnemyDeath escucha la muerte de MLHealth y desactiva el enemigo. La desaparición visual y la vida están separadas. Para respawn se necesita restaurar salud y estado: reactivar un GameObject muerto no equivale a llamar a Revive ni reinicia todo su comportamiento.

<!-- page -->
# Enemigos ataques melee rítmicos

## MLRhythmAttackGate

Componente en la raíz del enemigo con referencia al RhythmPlatformController. Attack On A y Attack On B son opciones independientes: A, B o ambas habilitan las activaciones aceptadas. Ninguna seleccionada impide los ataques rítmicos.

El ataque arma la espera y el gate acepta una activación posterior. `Arm()` prepara, `Consume()` consume la autorización y desarma. No acumula una cola de golpes por todos los beats anteriores. El enemigo debe estar preparado antes de recibir el evento válido.

## MLEnemyMeleeAttack

Se combina con MLEnemyAI, MLEnemyMovement, MLEnemyVision, MLHealth y el gate. Prepara una embestida y luego un salto hacia el jugador, con esperas rítmicas y recuperación. Los eventos OnChargeStarted, OnJumpStarted y OnLanded alimentan el sonido.

Ajustar rango de inicio, tiempo de preparación, velocidad y duración de embestida, velocidad vertical y horizontal de salto, recuperación y cooldown. Los respaldos del código incluyen rango 5, preparación 0.25 s, embestida 7 durante 0.6 s, salto vertical 12, límite horizontal 7, recuperación 0.7 s y cooldown 1.5 s. Revisar los overrides antes de balancear.

No alcanza con que B esté encendido: se necesita una nueva activación del canal seleccionado después de prepararse. Si A y B están habilitados, cualquiera puede liberar la siguiente acción preparada. Una activación no ejecuta embestida y salto simultáneamente.

La embestida y el salto ya iniciados continúan aunque cambie el canal. La sincronización controla su inicio, no congela la trayectoria. Antes de saltar se valida suelo, objetivo y trayectoria; el salto no se vuelve un misil teledirigido en el aire.

## Daño y ajustes

El daño del cuerpo lo resuelve MLContactDamage. No agregar otro EnemyDamage activo encima para simular el golpe. Para golpes con daños diferentes o ventanas específicas haría falta extender el módulo de daño; el componente actual usa un valor de contacto.

Probar por separado: A solamente, B solamente, A+B, ausencia de objetivo, pared delante y salto sin una llegada válida. El Boss utiliza otra implementación de ataque y no hereda automáticamente esta selección A+B.

<!-- page -->
# Enemigos proyectiles rítmicos

## MLRhythmProjectileAttack

Configurar rhythm, target, Fire On A, Fire On B y los colores por canal de movimiento. El disparo responde a eventos de activación, no a cada frame que el canal permanece activo. Este componente no exige visión del jugador para disparar mientras está habilitado.

| Selección | Al activarse A | Al activarse B |
| --- | --- | --- |
| Solo A | Dispara uno que se mueve en B | Los disparos B pueden moverse |
| Solo B | Los disparos A pueden moverse | Dispara uno que se mueve en A |
| A y B | Dispara uno de movimiento B | Dispara uno de movimiento A |

Cada proyectil conserva su propio canal: cambiar el canal de un nuevo disparo no cambia los anteriores. Los colores de respaldo son naranja para movimiento A y celeste para movimiento B.

## ProjectilShooter

El nombre del archivo y clase es ProjectilShooter, sin la segunda e de Projectile. Es el módulo reutilizable de emisión. Para este enemigo usar Event Driven: MLRhythmProjectileAttack solicita `FireOnce(...)`. Asignar objetivo, punto de salida, daño, velocidad, giro, vida, pool y presentación.

También soporta el modo continuo del Boss, con Event Driven apagado: mientras Rhythm C supera el threshold emite cada interval, 0.5 s por defecto. `Activate(...)` habilita ese uso y `Deactivate()` lo detiene y devuelve sus proyectiles al pool. Movement On B apagado selecciona movimiento A; encendido selecciona B. OnShot permite reproducir sonido. La sobrecarga de FireOnce configura objetivo, canal, color y controlador por unidad.

## ProjectilePool y HomingProjectile

ProjectilePool crea una cantidad fija de unidades. Initialize prepara los objetos; Rent obtiene uno libre; Return y ReturnAll los limpian. Si se agotan, no crece ilimitadamente.

HomingProjectile persigue al objetivo con giro limitado únicamente durante su ventana A o B. Permanece quieto, pero puede colisionar, durante la otra ventana. Su duración de 3 s representa movimiento efectivo, no tiempo detenido. Impactar jugador o terreno, perder al objetivo válido o agotar la vida devuelve la unidad al pool. Se limpia el TrailRenderer al reutilizarla para no dejar líneas entre posiciones antiguas.

<!-- page -->
# Enemigos Boss y arena

## BossChaseAI y BossContactDamage

Archivos en `Assets/Scripts/Enemies/`. El Boss actual es un objeto de escena; no se encontró un prefab Boss de personaje en el catálogo revisado. Usa BossChaseAI, no la combinación de MLEnemyAI y MLEnemyMeleeAttack de los enemigos comunes.

`BeginChase(...)` inicia la persecución del jugador. La IA elige embestida o salto ofensivo, prepara la acción y espera una activación de B. Esta selección sigue fija a B; las casillas A+B del enemigo melee común no la modifican. OnChaseStarted, OnChargePreparing, OnStompPreparing, OnChargeStarted, OnStompStarted y OnStompLanded permiten conectar presentación.

BossContactDamage combina daño e impulso. Ajustar damage y las fuerzas horizontal, vertical y duración del knockback. La dirección horizontal depende del signo de localScale.x del Boss. Solo aplica el impulso si MLHealth aceptó el daño y el jugador sigue vivo.

Configurar MLHealth con 15 para el balance inicial. Mantener las máscaras y la matriz de colisiones del cuerpo para que choque con Ground y no con las plataformas rítmicas. No confundir esta regla del cuerpo con la máscara de impacto de sus proyectiles.

## LevelManager

Archivo: `Assets/Scripts/Controllers/LevelManager.cs`. Asignar objective, boss, bossGround y player en el objeto de escena LevelManager. Estados: Exploration, Chase, Completed y Failed.

Al comenzar desactiva Boss y Boss Ground. OnCollected del instrumento inicia Chase, activa el suelo y el Boss y llama a los sistemas de persecución y disparo. BossDefeated o PlayerEscaped completan la fase de persecución; FailLevel marca el fallo. La conclusión desactiva la arena y el Boss. No implementa por sí sola recarga completa de escena.

## Boss Ground

Prefab: `Assets/Prefabs/Ground Tile map/Boss Ground.prefab`. Es geometría de arena, no un enemigo. Colocarlo como Tilemap bajo el Grid adecuado, comprobar colliders, tag/layer Ground y arrastrar su instancia exacta a bossGround. No depender solo del nombre: dos objetos llamados Boss Ground pueden llevar a asignar el equivocado.

<!-- page -->
# Enemigos trampas y vida visible

## MLEnemyHealthUI

Archivo: `Assets/Scripts/Health/MLEnemyHealthUI.cs`. Agregar al Boss o enemigo con MLHealth y configurar tamaño, separación vertical y colores. Construye una barra horizontal en un Canvas de mundo y sigue la parte superior del collider. La UI se mantiene independiente de los cambios de escala y orientación del actor.

La barra se actualiza por eventos de vida y se oculta al morir o desactivarse el actor. Aparece en ejecución: no es obligatorio que un Canvas hijo esté guardado dentro del prefab. Si no aparece, comprobar MLHealth, cámara, tamaño y separación vertical.

## SpikeTrap y EnemyDamage

Prefab: `Assets/Prefabs/Traps/Spikes.prefab`. SpikeTrap requiere Animator y recibe activationClip y rhythmType A, B o C. Escucha la activación del canal elegido y reproduce el clip mediante un PlayableGraph. Un PlayableGraph conecta el clip al Animator desde código; no necesita una transición nueva en un Animator Controller para cada disparo.

SpikeTrap anima, pero no decide el daño. EnemyDamage lo aplica en OnTriggerEnter2D a un MLHealth del objeto o sus padres y tiene respaldo para Health antiguo. No filtra exclusivamente al Player: usar layers/colliders para impedir impactos sobre objetivos no deseados.

Si la trampa solo debe dañar cuando está levantada, comprobar cómo el clip o la configuración habilita su collider. La selección de canal no convierte por sí sola EnemyDamage en una ventana de daño temporal.

## Prefabs de trampas antiguas

`Saw.prefab` usa Enemy_Sideways para desplazamiento lateral. `FireTrap.prefab` usa FireTrap; `ArrowTrap.prefab` usa ArrowTrap. Están en Assets/Prefabs/Traps. Revisar sus campos y el sistema Health compatible antes de mezclarlos con nuevos actores.

No reutilizar sus scripts como controlador de un enemigo moderno que ya tenga MLEnemyMovement. Para crear un enemigo nuevo, partir de uno de los dos prefabs de Enemies; para crear una trampa rítmica, partir de Spikes y revisar collider, clip y canal.

<!-- page -->
# Sistemas compartidos de vida y ritmo

## MLHealth

Archivo: `Assets/Scripts/Health/MLHealth.cs`. Agregar una instancia por actor. maxHealth define el máximo; startAtMaxHealth elige si comenzar lleno; startingHealth permite otro inicio; invulnerabilityDuration protege después de daño no letal. Current Health es visible en Inspector, pero el daño debe aplicarse mediante la API.

`TakeDamage(float)` devuelve si aceptó el golpe; rechaza valores no positivos, actores muertos e invulnerables. `Heal(float)` cura actores vivos; `Kill()` fuerza la muerte; `Revive()` o `Revive(float)` restaura un actor muerto. No confundir vida cero editada en Inspector con una llamada a Kill.

OnHealthChanged recibe vida actual y máxima. OnDamaged y OnHealed reciben cantidad aplicada. OnInvulnerabilityStarted y OnInvulnerabilityEnded permiten presentación. OnDying ocurre antes de OnDied para reproducir muerte antes de desactivar al actor. OnRevived informa la recuperación.

## RhythmPlatformController y RangeFrecuencyObtainer

Controlador: `Assets/Scripts/Controllers/`. Detector: `Assets/Scripts/Audio/Optimization/`. El controlador expone eventos de activación A, B y C y estado de las plataformas. El detector recibe espectro, bandas y threshold para calcular SoundON; DetectionEnabled permite bloquear la detección.

La configuración actual da prioridad a A si A y B superan el umbral a la vez. C funciona de manera independiente. Sin nueva detección, A/B pueden conservar su último estado: no asumir que el silencio equivale a desactivar ambos. Ajustar thresholds escuchando las nuevas pistas, sin interpretar volumen de un motivo como señal rítmica.

## RhythmPlatforms y MLDamageAtRhythmPlatforms

Carpeta: `Assets/Scripts/Platforms/`. RhythmPlatforms activa la plataforma y resuelve jugadores superpuestos. Si puede expulsarlos a una posición válida, lo hace; si no, solicita a MLPlayerMovement un bloqueo mientras está activa. Siempre se activa la plataforma.

El bloqueo ignora únicamente el par jugador/plataforma implicado, conserva la colisión con el piso y termina cuando se liberan todas las plataformas que lo retenían. MLDamageAtRhythmPlatforms separa el daño de esa lógica y usa MLHealth. Congelar no significa matar automáticamente.

<!-- page -->
# Audio de Player y Enemigos

Carpeta de clases: `Assets/Scripts/Audio/`. Perfiles: `Assets/Sound/Audio Profiles/`.

## MLSceneAudio

Está en el objeto LevelManager y prepara el audio al iniciar. Asignar player, level, los seis clips musicales, musicOutput y los cuatro perfiles: Player, Melee, Projectile y Boss. Registra los actores MLHealth presentes al comienzo, incluido el Boss inactivo, y agrega MLCharacterSFX y receptores de pasos donde corresponde.

No registra automáticamente enemigos instanciados más tarde. Un sistema de spawn necesitará extender ese registro o preparar explícitamente los componentes y perfiles. No confiar en que duplicar un enemigo durante Play lo conectará a toda la música y los SFX.

## MLCharacterSFX

Escucha vida, detección, ataques y skills para reproducir el cue del perfil. Daño no letal reproduce hurt; muerte usa death mediante OnDying. Los skills conectan OnGroundJump → jump, OnAirJump → airJump, dash guitarra → guitarDash y dash bombo → bomboDash. No agregar otro evento de animación para el mismo sonido, porque duplicaría su disparo.

## MLActorAudioProfile y MLSoundCue

Crear un perfil desde Create → Music Below → Actor Audio Profile. Asignar output y clips para step, alert, hurt, death, shot, jump, land, charge, prepare, guitarDash, bomboDash y airJump según el actor. MLSoundCue es el tipo de datos contenido en el perfil, no otro componente para agregar al GameObject.

Cada cue ofrece clips, notesE, notesB, notesA, tonal, volume, pitch y minimumInterval. Los sufijos de variantes se representan como múltiples clips en las listas; la reproducción no escanea carpetas ni interpreta nombres nuevos automáticamente. Al agregar un archivo, asignarlo al cue correspondiente.

Si notesE tiene entradas, se usa el ciclo E → B → A; completar los tres grupos. El ciclo es independiente por actor y por cue, no una progresión global compartida entre todos los skills. Solo avanza cuando el pool acepta la reproducción. Evita repetir la misma variante si hay otra disponible. Sonidos tonal o con ciclo de notas usan pitch 1; los demás toman el rango aleatorio configurado.

<!-- page -->
# Audio fuentes música y snapshots

## MLAudioPool y MLEnemyAnimationEvents

MLAudioPool crea voces reutilizables bajo LevelManager, con nombres SFX Voice. Son AudioSources de efectos compartidos: por eso no hay un AudioSource permanente por cada dash debajo del Player. El pool predeterminado tiene 32 voces. Una muerte importante puede reemplazar una voz antigua; un efecto ordinario puede omitirse si se agotan.

La atenuación de enemigos depende de distancia al jugador; los efectos del jugador no usan esa atenuación. Las voces sobreviven a desactivar el actor, permitiendo terminar el sonido de muerte. MLEnemyAnimationEvents vive en el objeto del Animator y su `Footstep()` delega en MLCharacterSFX, que valida movimiento y suelo.

## AudioSourceController

Coordina las pistas musicales con el mismo inicio DSP mediante PlayScheduled, tiempo inicial común, loop y pitch 1. MLSceneAudio reconfigura su lista sourceMusic en ejecución. No reproducir cada stem por separado con Play si se pretende conservar sincronía.

Las seis pistas de `Assets/Music/Music El robo/` son Robo 1 pista, Boom Platforms A, Bap Platforms B, Robo Boss Platform C, Robo Enemy1_Melee y Robo Enemy1_Projectil. MLSceneAudio reutiliza fuentes A/B/C y crea Robo Base, Melee Motif y Projectile Motif bajo LevelManager. Las pistas viejas pueden seguir viéndose en Edit Mode: la sustitución sucede al iniciar.

Los motivos continúan sincronizados aunque su volumen sea cero. Para cada tipo se usa la distancia al enemigo vivo activo más cercano; no se suman pistas por cada enemigo. nearDistance, farDistance, fadeSeconds y motifVolume ajustan la mezcla. La pista C y su detección se habilitan durante la fase del Boss.

## AudioSnapshotManager y AudioSnapshotZone

AudioSnapshotManager contiene normalSnapshot y una lista de id, snapshot, priority y transitionDuration. `RequestSnapshot(owner, id)` solicita uno; `ReleaseSnapshot(owner)` retira la solicitud. Gana la mayor prioridad y, a igualdad, la solicitud más reciente.

AudioSnapshotZone se coloca en Water con BoxCollider2D trigger, referencia al manager y al jugador, e id como PlayerOnWater. Cuenta los colliders del jugador para no volver a normal antes de que todos salgan. Para otro efecto de ambiente, crear otro id en el manager y otra zona; sin solicitudes vuelve al snapshot normal.

<!-- page -->
# Referencia de conexiones

## Eventos principales

| Emisor | Evento | Uso habitual |
| --- | --- | --- |
| MLHealth | OnHealthChanged | Barras de vida |
| MLHealth | OnDying | Sonido de muerte antes de desactivar |
| MLHealth | OnDied | Fin de actor o nivel y pérdida de moneda |
| InstrumentsCollectible | OnCollected | LevelManager inicia persecución |
| PlayerDashSkill y PlayerBomboDashSkill | OnDashStarted | Sonido y proyectil opuesto |
| PlayerBomboJumpSkill | OnAirJump | Sonido bombo y proyectil inferior |
| MLEnemyAI | OnAlerted | Sonido de detección |
| ProjectilShooter | OnShot | Sonido de lanzamiento |
| RhythmPlatformController | OnPlatformsAActivated y OnPlatformsBActivated | Gates y emisión por beat |
| LevelManager | OnChaseStarted y finales | Mezcla musical y fase del Boss |

Las suscripciones automáticas ya conectan estos módulos. Agregar además listeners manuales en Inspector que llamen a la misma acción puede duplicar un sonido, disparo o cambio de estado.

## Crear un lanzador de cada tipo

Duplicar una variante del prefab de proyectiles. Mantener Event Driven. Seleccionar Fire On A, Fire On B o ambos; asignar target y rhythm. Ajustar el pool según cantidad simultánea y vida efectiva. Probar que los disparos detenidos siguen bloqueados por terreno y no atraviesan al jugador.

## Crear otro melee

Duplicar el prefab melee, elegir Attack On A/B, configurar visión, velocidades, vida y daño. Conservar el gate y el módulo de salto. Si se cambia el tamaño del gráfico, revisar también collider, sondeos, punto de barra y trayectoria.

## Agregar un sonido nuevo

Importar en SFX, seleccionar el perfil del actor y asignar las variantes al cue correcto. Para notas afinadas completar E, B y A y conservar pitch 1. Para pasos marcar los fotogramas reales de apoyo con Footstep; para skills usar los eventos de lógica existentes.

<!-- page -->
# Diagnóstico y clases anteriores

## Problemas frecuentes

| Síntoma | Revisar primero |
| --- | --- |
| No se activa Boss Ground | Referencia bossGround de la instancia y OnCollected del objetivo correcto |
| La arena queda al morir el Boss | MLHealth del Boss referenciado, suscripción de LevelManager y estado Chase |
| Melee prepara y nunca golpea | Gate armado, canal seleccionado y nuevas activaciones posteriores |
| Lanzador dispara sin ver al Player | Comportamiento actual del módulo rítmico; visión solo gobierna persecución |
| Proyectil parece vivir demasiado | En enemigos la vida cuenta solo movimiento efectivo |
| No hay sonido de skill | MLSceneAudio, perfil del actor, cue, salida del mixer y voces en Play |
| Falta una nota del ciclo | Listas E, B y A completas; no se completa a partir del nombre del archivo |
| Pasos duplicados | Animation Events repetidos o dos receptores/configuraciones del mismo paso |
| Se traba contra suelo o pared | Collider, material, geometría Tilemap y máscaras de movimiento |

## Componentes anteriores y compatibilidad

PlayerMovement, PlayerAttack y `Assets/Scripts/Attack/Projectile.cs` pertenecen al flujo anterior. Health y HealthBar son el sistema de vida/UI anterior. Para los actores nuevos usar MLPlayerMovement, los skills separados y MLHealth/MLHealthBar. HealthCollectible y EnemyDamage contienen compatibilidad explícita con ambos sistemas.

EnemieProjectile, ArrowTrap, FireTrap y Enemy_Sideways pertenecen a trampas/proyectiles anteriores; no son HomingProjectile ni el pool rítmico. `Assets/Prefabs/Projectiles/FireBall.prefab` y `Arrow enemie.prefab` tampoco son los proyectiles modernos generados en ejecución.

Existe más de un Platform Rhythm Controller en Prefabs: uno en Controllers y otro en Rhytm Platforms. Elegir la referencia utilizada por la escena actual y revisar sus conexiones; el nombre idéntico no garantiza igual configuración.

## Prueba mínima después de crear una variante

Comprobar desplazamiento, suelo, detección, un ataque por beat, cada canal seleccionado, daño e invulnerabilidad, muerte y barra. Para Player probar encadenar ambos dashes, cooldown separado, salto normal sin disparo y salto aéreo con disparo. Finalmente recoger el instrumento, comprobar aparición y desaparición de Boss Ground y escuchar música, pasos, notas y muerte en Play Mode.
