# Guía de Estudio y Defensa Oral — FPS Militar 3D en Unity (C#)

Esta guía documenta la arquitectura lógica completa del proyecto, la función de cada script, todas sus variables serializadas/públicas y exactamente dónde y por qué se aplica cada concepto evaluado por la cátedra.

---

## 1. Arquitectura General por Carpetas

El código está organizado en 5 carpetas bajo `Assets/Scripts/`:

1. **`Managers`**: Control del flujo de partida, estados globales, puntaje, objetivos (`X/3`), interfaz lógica (`UIManager`), persistencia con `PlayerPrefs` e interfaz común de daño (`IDamageable`).
2. **`Player`**: Movimiento en primera persona (`PlayerController`), vida y derrota (`PlayerHealth`) e interacción por Raycast (`PlayerInteraction`).
3. **`Weapons`**: Sistema polimórfico de armas (`Weapon`, `AssaultRifle`, `SniperRifle`), selector por arreglo (`WeaponManager`) y proyectiles físicos (`Bullet`).
4. **`Enemies`**: Máquina de estados finitos (`EnemyBase`) con `enum`, `NavMeshAgent`, `Physics.Raycast`, drops aleatorios y 3 subclases diferenciadas (`SniperEnemy`, `PatrolSoldierEnemy`, `HeavyGuardEnemy`).
5. **`Items`**: Base abstracta para drops (`CollectibleItem`), los 3 drops (`DogTagPickup`, `MedkitPickup`, `AdrenalineAmmoPickup`) y el objetivo de misión (`MedicalSupplyCrate`).

---

## 2. Mapa de Conceptos Evaluados por la Cátedra

| Concepto Evaluado | Dónde se Implementa | Cómo Funciona |
|---|---|---|
| **Inputs y `Time.deltaTime`** | `PlayerController`, `Weapon`, `WeaponManager`, `PlayerInteraction`, `SniperRifle`, `CollectibleItem`, `EnemyBase` | Lectura de ejes (`Horizontal`, `Vertical`, `Mouse X`, `Mouse Y`, `Mouse ScrollWheel`) y teclas (`LeftShift`, `Jump`, `1`, `2`, `R`, `E`, `Escape`, clics). Movimiento, gravedad, rotación de cámara/enemigos, interpolación de FOV y rotación de ítems escalados con `Time.deltaTime` para ser independientes del framerate. |
| **Arreglos (`[]`)** | `WeaponManager` (`Weapon[] weapons`), `EnemyBase` (`Transform[] waypoints`, `GameObject[] lootPrefabs`), `Weapon` / `PlayerInteraction` (`RaycastHit[]`) | Alternar armas por índice (`0`/`1`) o aritmética modular en rueda del mouse; recorrer puntos de patrulla cíclicamente con `% waypoints.Length`; elegir drop aleatorio con `Random.Range(0, lootPrefabs.Length)`. |
| **Instancias (`Instantiate`) y Proyectiles Físicos** | `Weapon.SpawnBullet`, `EnemyBase.SpawnEnemyBullet`, `EnemyBase.SpawnRandomLoot`, `Bullet` | Creación dinámica de balas con `Rigidbody` (`CollisionDetectionMode.ContinuousDynamic`), velocidad aplicada al vector dirección y detección de impacto mediante `OnCollisionEnter` e interfaz `IDamageable`. |
| **Mira Telescópica (Zoom FOV)** | `SniperRifle.HandleAim` y `ResetAim` | Al mantener clic derecho (`Input.GetMouseButton(1)`), interpola suavemente `Camera.main.fieldOfView` con `Mathf.Lerp`, activa el `GameObject scopeOverlay`, oculta el modelo del arma y reduce sensibilidad de mouse. |
| **Corrutinas (`IEnumerator`)** | `Weapon` (`FireCooldownCoroutine`, `ReloadCoroutine`), `PlayerController` (`AdrenalineBoostCoroutine`), `EnemyBase` (`AttackCooldownCoroutine`), `PatrolSoldierEnemy` (`BurstFireCoroutine`) | Control temporal asíncrono sin bloquear el hilo principal: cadencia entre disparos, recarga con `R`, potenciador de adrenalina por 5 segundos y disparo en ráfaga de enemigos. |
| **FSM (`enum`) + `Physics.Raycast` + `NavMesh`** | `EnemyBase` (`EnemyState`), `SniperEnemy`, `PatrolSoldierEnemy`, `HeavyGuardEnemy` | Estados `Patrulla`, `Persecucion`, `Ataque` y `Muerto` evaluados en `switch (currentState)`. Visión sin atravesar paredes con `Physics.Raycast` e `Ignore` de triggers. Navegación inteligente por el terreno con `NavMeshAgent`. |
| **POO (Herencia, Polimorfismo e Interfaces)** | `IDamageable`, `Weapon` (abstracta), `EnemyBase` (abstracta), `CollectibleItem` (abstracta) | Reutilización total de lógica compartida en clases base y especialización mediante `override` (`HandleAim`, `PerformAttack`, `OnPatrolState`, `ApplyEffect`) y contratos polimórficos (`TakeDamage`). |
| **Triggers y Recolectables** | `CollectibleItem`, `DogTagPickup`, `MedkitPickup`, `AdrenalineAmmoPickup`, `MedicalSupplyCrate`, `PlayerInteraction` | `OnTriggerEnter` con `CompareTag("Player")` para drops; interacción con `E` + `Physics.RaycastAll` (o trigger opcional) para robar las 3 cajas médicas. |
| **Gestión de Juego, UI Lógica y `PlayerPrefs`** | `GameManager`, `UIManager` | Singleton de estado (`Menu`, `Jugando`, `Victoria`, `Derrota`), pausa por `Time.timeScale`, recarga limpia de escena con `SceneManager`, métodos públicos para botones y persistencia en disco con claves `"HighScore"`, `"TotalKills"` y `"TotalCajas"`. |

---

## 3. Explicación Detallada por Script

### Carpeta `Managers`

#### `IDamageable.cs`
- **Propósito:** Interfaz que define el contrato `void TakeDamage(float amount);`.
- **Por qué se usa:** Permite que `Bullet` dañe tanto al jugador (`PlayerHealth`) como a cualquier tipo de enemigo (`EnemyBase`) sin depender de sus clases concretas ni repetir `if/else` por tipo de componente.

#### `GameManager.cs`
- **Propósito:** Orquestador central del ciclo de vida de la partida, puntajes, objetivos y persistencia.
- **Enum:** `GameState { Menu, Jugando, Victoria, Derrota }`.
- **Variables clave:**
  - `Instance`: propiedad Singleton estática para acceso global controlado.
  - `skipMenuOnReload`: bandera estática que permite que al pulsar **Reiniciar** se recargue la escena e inicie directamente en `Jugando` sin volver a mostrar la pantalla de inicio; al pulsar **Menú** vuelve a `false` para mostrar la pantalla inicial.
  - `[SerializeField] int totalCratesRequired = 3`: cantidad de cajas necesarias para ganar.
  - `[SerializeField] string menuSceneName = ""`: opcional por si el menú inicial está en otra escena; si queda vacío, reinicia sobre la misma escena.
  - Contadores de sesión (`currentScore`, `cratesCollected`, `sessionKills`) y acumulados persistentes (`highScore`, `totalKills`, `totalCratesAllTime`).
- **Métodos principales:**
  - `LoadPlayerPrefs()` / `SavePlayerPrefs()`: leen y guardan `"HighScore"`, `"TotalKills"` y `"TotalCajas"` usando `PlayerPrefs.GetInt`, `PlayerPrefs.SetInt` y `PlayerPrefs.Save()`.
  - `PlayGame()`: fija `currentState = GameState.Jugando`, `Time.timeScale = 1f`, bloquea el cursor y actualiza HUD.
  - `AddScore(int)`: suma puntos y actualiza `HighScore` automáticamente si se supera el récord.
  - `RegisterEnemyKill(int)`: incrementa `TotalKills`, guarda en `PlayerPrefs` y llama a `AddScore`.
  - `CollectCrate(int)`: incrementa `cratesCollected` y `TotalCajas`, guarda en `PlayerPrefs`, actualiza `X/3` y dispara `TriggerVictory()` al alcanzar `3/3`.
  - `TriggerVictory()` / `TriggerDefeat()`: detienen el tiempo (`Time.timeScale = 0f`), desbloquean el cursor, guardan récords y muestran el panel correspondiente.
  - `RestartGame()` / `ReturnToMenu()`: restablecen `Time.timeScale = 1f` y recargan la escena vía `SceneManager.LoadScene`.
  - `SetCursorLocked(bool)`: centraliza `Cursor.lockState` y `Cursor.visible`.

#### `UIManager.cs`
- **Propósito:** Desacopla completamente la actualización visual de textos, barras y paneles de la lógica del juego.
- **Variables `[SerializeField]`:**
  - Paneles (`GameObject`): `startPanel`, `hudPanel`, `victoryPanel`, `defeatPanel`, `interactPromptPanel`, `adrenalineIndicator`.
  - Controles HUD/Menú: `healthSlider` (`Slider`), `healthFillImage` (`Image`), `healthText`, `ammoText`, `activeWeaponText`, `scoreText`, `finalScoreText`, `cratesText`, `highScoreText`, `totalKillsText`, `totalCratesText`, `reloadingText` (`TMP_Text`).
- **Métodos públicos:**
  - `ShowStartScreen()`, `ShowHudScreen()`, `ShowVictoryScreen()`, `ShowDefeatScreen()`: activan únicamente el panel correspondiente.
  - `UpdateHealth(float, float)`, `UpdateAmmo(int, int)`, `UpdateActiveWeapon(string)`, `UpdateScore(int)`, `UpdateCrates(int, int)`, `UpdatePersistentStats(int, int, int)`.
  - `SetInteractPrompt(bool)`, `SetAdrenalineActive(bool)`, `SetReloading(bool)`.
  - Callbacks para botones (`OnPlayButtonPressed`, `OnRestartButtonPressed`, `OnMenuButtonPressed`): delegan en `GameManager.Instance`.
- **Seguridad:** Cada referencia se valida contra `null` antes de usarse, evitando errores `NullReferenceException` si algún elemento opcional no fue asignado en el Inspector.

---

### Carpeta `Player`

#### `PlayerController.cs`
- **Propósito:** Controlador FPS en primera persona (movimiento, salto, sprint, cámara, cursor y efecto temporal de adrenalina).
- **Requiere:** `[RequireComponent(typeof(CharacterController))]`.
- **Variables `[SerializeField]`:**
  - `cameraTransform`: transform de la cámara en primera persona (si queda vacío usa `Camera.main.transform`).
  - `weaponManager`: referencia al gestor de armas para potenciar la cadencia durante la adrenalina.
  - `walkSpeed` (`6`), `sprintSpeed` (`9.5`), `jumpHeight` (`1.5`), `gravity` (`-19.62`), `mouseSensitivity` (`200`), `maxLookAngle` (`85`).
- **Lógica clave:**
  - `HandleCursorToggle()`: `Escape` alterna bloqueo/desbloqueo de cursor; clic izquierdo mientras está desbloqueado vuelve a bloquearlo en partida.
  - `HandleLook()`: lee `Mouse X` y `Mouse Y` multiplicados por sensibilidad y `Time.deltaTime`, aplica `Mathf.Clamp` al ángulo vertical `xRotation` para evitar girar 360° verticalmente y rota el cuerpo del jugador en el eje `Y`.
  - `HandleMovement()`: lee `Horizontal` y `Vertical`, normaliza el vector diagonal para no moverse más rápido en diagonal, aplica sprint con `LeftShift` (solo al avanzar) y multiplicador de adrenalina, calcula salto físico con `Mathf.Sqrt(jumpHeight * -2f * gravity)` cuando `characterController.isGrounded` es verdadero e integra gravedad con `Time.deltaTime`.
  - `ActivateAdrenaline(...)` + `AdrenalineBoostCoroutine(...)`: corrutina que aumenta `adrenalineSpeedMultiplier` y `fireRateMultiplier` durante 5 segundos y los restaura a `1f` al terminar. Si se agarra otra adrenalina mientras está activa, detiene la corrutina anterior y reinicia la duración sin superponer errores.

#### `PlayerHealth.cs`
- **Propósito:** Administra la salud del jugador e implementa `IDamageable`.
- **Variables `[SerializeField]`:** `maxHealth` (`100`).
- **Lógica clave:**
  - `TakeDamage(float)`: descarta daño si ya está muerto o el juego no está en `Jugando`, resta vida con `Mathf.Max(0f, ...)`, actualiza `UIManager` y si llega a `0` dispara `GameManager.Instance.TriggerDefeat()`.
  - `Heal(float)`: suma vida sin superar `maxHealth` (`Mathf.Min`) y actualiza `UIManager`.

#### `PlayerInteraction.cs`
- **Propósito:** Detecta cajas de suministros cercanas frente a la mira del jugador y permite robarlas con la tecla `E`.
- **Variables `[SerializeField]`:** `cameraTransform`, `interactDistance` (`3.5`), `interactLayerMask`, `interactKey` (`KeyCode.E`).
- **Lógica clave:** Lanza `Physics.RaycastAll` desde la cámara con `QueryTriggerInteraction.Collide` para detectar objetos con `MedicalSupplyCrate`, ignorando el collider del propio jugador y triggers ajenos para que las paredes sí bloqueen la interacción. Muestra el indicador de interacción en `UIManager` y ejecuta `targetCrate.Collect(gameObject)` al presionar `E`.

---

### Carpeta `Weapons`

#### `Bullet.cs`
- **Propósito:** Proyectil físico reutilizado por las armas del jugador y de los enemigos.
- **Requiere:** `[RequireComponent(typeof(Rigidbody), typeof(Collider))]`.
- **Variables `[SerializeField]`:** `lifeTime` (`4`), `useGravity` (`false`).
- **Lógica clave:**
  - `Initialize(...)`: recibe daño, velocidad, dirección, tag del tirador (`"Player"` o `"Enemy"`) y su `Collider`. Llama a `Physics.IgnoreCollision` con el tirador para impedir auto-impactos al instanciar el proyectil, activa `CollisionDetectionMode.ContinuousDynamic` para evitar que balas rápidas atraviesen paredes o enemigos (tunneling), y asigna `rb.velocity`.
  - `OnCollisionEnter(Collision)`: usa la bandera `hasHit` para evitar doble daño en un mismo frame, ignora colisiones con el mismo tag del tirador, busca `IDamageable` mediante `GetComponentInParent<IDamageable>()` (verificando que tampoco pertenezca al bando tirador para evitar fuego amigo entre enemigos) y destruye la bala tras impactar.

#### `Weapon.cs`
- **Propósito:** Clase base abstracta para todas las armas del jugador. Centraliza disparo físico, raycast de apuntado al centro de pantalla, munición, cadencia y recarga.
- **Variables `[SerializeField]`:** `weaponName`, `isAutomatic`, `damage`, `fireCooldown`, `bulletSpeed`, `magazineSize`, `startingReserveAmmo`, `reloadTime`, `bulletPrefab`, `firePoint`, `aimLayerMask`.
- **Lógica clave:**
  - `InitializeWeapon()`: inicializa cargador y reserva una única vez, permitiendo recargar munición incluso antes de equipar por primera vez un arma secundaria.
  - `SpawnBullet()`: calcula el punto objetivo con un raycast desde el centro de `Camera.main` (ignorando al jugador) para que el proyectil físico instanciado en `firePoint.position` converja exactamente hacia donde apunta la retícula.
  - `FireCooldownCoroutine()`: controla la cadencia (`fireCooldown` dividido por `weaponManager.FireRateMultiplier` para reflejar el potenciador de adrenalina).
  - `ReloadCoroutine()`: activada con `R` o automáticamente al intentar disparar sin balas con reserva disponible; espera `reloadTime` y transfiere balas de la reserva al cargador.
  - `OnDeselect()` y `OnDisable()`: cancelan corrutinas activas y resetean `isReloading`, `canFire` y el zoom para evitar que un arma quede bloqueada o con zoom pegado al cambiar de arma a mitad de recarga.

#### `AssaultRifle.cs`
- **Propósito:** Subclase de `Weapon` configurada como fusil de asalto automático de corta/media distancia.
- **Configuración (`Reset()`):** `isAutomatic = true`, `damage = 25`, `fireCooldown = 0.12`, `bulletSpeed = 75`, `magazineSize = 30`, `startingReserveAmmo = 120`, `reloadTime = 1.6`.

#### `SniperRifle.cs`
- **Propósito:** Subclase de `Weapon` configurada como francotirador semiautomático de larga distancia con mira telescópica.
- **Variables `[SerializeField]` adicionales:** `normalFOV` (`60`), `scopedFOV` (`20`), `zoomSpeed` (`10`), `scopedSensitivityMultiplier` (`0.4`), `scopeOverlay` (`GameObject`), `weaponVisual` (`GameObject`).
- **Lógica clave:** Sobrescribe `HandleAim()` para detectar clic derecho (`Input.GetMouseButton(1)` mientras no recarga), activar `scopeOverlay`, ocultar opcionalmente el modelo 3D `weaponVisual`, suavizar `Camera.main.fieldOfView` con `Mathf.Lerp` y reducir la sensibilidad de apuntado. Sobrescribe `ResetAim()` para restaurar FOV, sensibilidad y visibilidad inmediatamente al soltar, recargar o cambiar de arma.

#### `WeaponManager.cs`
- **Propósito:** Administra el arreglo `Weapon[] weapons` y permite alternar entre armas.
- **Variables `[SerializeField]`:** `Weapon[] weapons`.
- **Lógica clave:**
  - En `Start()` inicializa todas las armas del arreglo, las desactiva y selecciona el índice `0` (Fusil de Asalto).
  - En `Update()` cambia con teclas `1` (`Alpha1`), `2` (`Alpha2`) o con la rueda del ratón (`Mouse ScrollWheel`) usando aritmética modular cíclica.
  - Expone `AddAmmoToActiveWeapon(int)`, `AddAmmoToAllWeapons(int)` y `SetFireRateMultiplier(float)` consumidos por el ítem de adrenalina/munición y el controlador del jugador.

---

### Carpeta `Enemies`

#### `EnemyBase.cs`
- **Propósito:** Clase base abstracta para la IA enemiga. Implementa la Máquina de Estados Finitos (`EnemyState`), detección por `Physics.Raycast`, desplazamiento por `NavMeshAgent`, combate con proyectiles y suelta aleatoria de loot al morir.
- **Enum:** `EnemyState { Patrulla, Persecucion, Ataque, Muerto }`.
- **Requiere:** `[RequireComponent(typeof(NavMeshAgent))]`.
- **Variables `[SerializeField]`:**
  - Estadísticas y navegación: `maxHealth`, `patrolSpeed`, `chaseSpeed`, `rotationSpeed`, `detectionRange`, `attackRange`, `visionAngle`, `loseSightDuration`, `waypointTolerance`.
  - Combate y muerte: `bulletDamage`, `bulletSpeed`, `attackCooldown`, `scoreValue`, `lootSpawnHeight`, `destroyDelay`.
  - Referencias y arreglos: `eyePoint`, `firePoint`, `bulletPrefab`, `visionMask`, `Transform[] waypoints`, `GameObject[] lootPrefabs`.
- **Lógica de la FSM:**
  - `Patrulla` (`OnPatrolState`): recorre `waypoints[]` en bucle (`(currentWaypointIndex + 1) % waypoints.Length`) o custodia su `guardPosition` inicial si el arreglo está vacío. Si `CanSeePlayer(false)` detecta al jugador, pasa a `Persecucion` o `Ataque`.
  - `Persecucion` (`OnChaseState`): persigue la última posición conocida del jugador usando `agent.SetDestination(...)`. Si entra en `attackRange` con línea de visión, pasa a `Ataque`; si pierde visión durante `loseSightDuration`, regresa a `Patrulla`.
  - `Ataque` (`OnAttackState`): detiene al `NavMeshAgent`, rota hacia el jugador y dispara respetando `canShoot` (`PerformAttack` + `AttackCooldownCoroutine`). Si pierde línea de visión o sale de rango, vuelve a `Persecucion`.
  - `Muerto` (`Die`): detiene corrutinas y `NavMeshAgent`, desactiva colliders, instancia un ítem aleatorio de `lootPrefabs[]`, registra la baja/puntaje en `GameManager` y destruye el objeto.
- **Visión (`CanSeePlayer`):** Valida distancia (`detectionRange`), ángulo de visión (`visionAngle`, ignorado en estado de alerta) y lanza `Physics.Raycast` con `QueryTriggerInteraction.Ignore` verificando que el primer objeto impactado tenga tag `"Player"` (sin atravesar paredes).
- **Reacción al daño:** Si recibe un disparo estando en `Patrulla`, pasa inmediatamente a `Persecucion` hacia la posición del jugador.

#### `SniperEnemy.cs`
- **Propósito:** Tipo de enemigo *Vigía / Francotirador*.
- **Comportamiento:** Sobrescribe `OnPatrolState()` para quedarse quieto en su puesto escaneando horizontalmente con una función senoidal (`Mathf.Sin`) y `OnChaseState()` para no abandonar su posición elevada si `chaseSpeed == 0`, manteniendo largo rango de Raycast (`60`), cadencia lenta (`2.5s`) y alto daño (`45`).

#### `PatrolSoldierEnemy.cs`
- **Propósito:** Tipo de enemigo *Soldado de Patrulla*.
- **Variables `[SerializeField]` adicionales:** `burstCount` (`3`), `timeBetweenBurstShots` (`0.15`).
- **Comportamiento:** Recorre `waypoints[]`, persigue al jugador y sobrescribe `PerformAttack()` para ejecutar `BurstFireCoroutine()`, disparando ráfagas de 3 balas de daño medio (`12` c/u) con pausa entre ráfagas.

#### `HeavyGuardEnemy.cs`
- **Propósito:** Tipo de enemigo *Guardia Pesado (Asalto)*.
- **Comportamiento:** Configurado con mucha vida (`250`), movimiento lento (`1.8` / `2.6`), rango de ataque corto (`10`) y alto daño por disparo (`30`), pensado para custodiar las cajas de curación dentro de cada campamento.

---

### Carpeta `Items`

#### `CollectibleItem.cs`
- **Propósito:** Clase base abstracta para los drops recolectables por trigger.
- **Requiere:** `[RequireComponent(typeof(Collider))]`. Fuerza `isTrigger = true` en `Awake()` para evitar errores de configuración.
- **Lógica clave:** Rota suavemente con `Time.deltaTime` y en `OnTriggerEnter` valida `CompareTag("Player")` antes de invocar `ApplyEffect(other.gameObject)`. Solo destruye el ítem si `ApplyEffect` devuelve `true`.

#### `DogTagPickup.cs`
- **Propósito:** Drop *Chapas (Dog Tags)*.
- **Variables `[SerializeField]`:** `scorePoints` (`50`).
- **Efecto:** Suma puntaje en `GameManager.Instance.AddScore(scorePoints)`.

#### `MedkitPickup.cs`
- **Propósito:** Drop *Botiquín / Vendas*.
- **Variables `[SerializeField]`:** `healAmount` (`30`), `collectWhenFullHealth` (`true`).
- **Efecto:** Obtiene `PlayerHealth` y restaura vida mediante `Heal(healAmount)`.

#### `AdrenalineAmmoPickup.cs`
- **Propósito:** Drop *Adrenalina / Munición*.
- **Variables `[SerializeField]`:** `ammoAmount` (`30`), `refillAllWeapons` (`false`), `boostDuration` (`5`), `speedMultiplier` (`1.4`), `fireRateMultiplier` (`1.5`).
- **Efecto:** Recarga munición de reserva en `WeaponManager` e inicia la corrutina de potenciador temporal en `PlayerController` durante 5 segundos.

#### `MedicalSupplyCrate.cs`
- **Propósito:** Representa cada una de las 3 *Cajas de Curación Objetivo* ubicadas en los campamentos enemigos.
- **Requiere:** `[RequireComponent(typeof(Collider))]`.
- **Variables `[SerializeField]`:** `healAmount` (`25`), `bonusScore` (`250`), `collectOnTrigger` (`false`), `destroyOnCollect` (`true`).
- **Lógica clave:** Puede recolectarse mediante `PlayerInteraction` (`E` + Raycast) o por trigger si se habilita `collectOnTrigger`. Al recolectarse (`Collect`), evita doble recolección con `isCollected`, cura al jugador, oculta el aviso de interacción y llama a `GameManager.Instance.CollectCrate(bonusScore)` para avanzar el contador `X/3` y disparar la victoria en `3/3`.

---

## 4. Preguntas Típicas de Defensa Oral (Guía Rápida)

1. **¿Por qué la corrutina de la adrenalina se ejecuta en `PlayerController` y no en `AdrenalineAmmoPickup`?**
   Porque al recoger el ítem se ejecuta `Destroy(gameObject)`. En Unity, destruir un `GameObject` detiene inmediatamente todas las corrutinas que pertenezcan a sus componentes, por lo que el efecto nunca duraría los 5 segundos. Ejecutarla en `PlayerController` garantiza que el temporizador se complete y también permite reiniciar la duración si se recoge otro potenciador.

2. **¿Cómo evitás que el jugador o los enemigos se disparen a sí mismos al instanciar la bala?**
   Al instanciar el proyectil, `Bullet.Initialize` recibe el tag del tirador y su `Collider`, llama a `Physics.IgnoreCollision(bulletCollider, ownerCollider)` y además en `OnCollisionEnter` verifica el tag antes de aplicar daño vía `IDamageable`.

3. **¿Cómo asegurás que una bala rápida del francotirador no atraviese paredes o enemigos?**
   En `Bullet.Initialize` se configura `rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;` en el `Rigidbody` para realizar detección continua de colisiones entre frames físicos.

4. **¿Qué pasa si cambiás de arma mientras estás recargando o apuntando con la mira telescópica?**
   `Weapon.OnDeselect()` y `Weapon.OnDisable()` llaman a `StopAllCoroutines()`, restablecen `isReloading = false` y `canFire = true`, e invocan `ResetAim()` (que apaga `scopeOverlay`, restaura el modelo del arma, devuelve `Camera.main.fieldOfView` a `60` y normaliza la sensibilidad del mouse).

5. **¿Cómo garantizás que la visión del enemigo (`Physics.Raycast`) no atraviese paredes ni se bloquee con ítems tirados en el suelo?**
   En `EnemyBase.CanSeePlayer`, se lanza `Physics.Raycast` con `QueryTriggerInteraction.Ignore` para ignorar triggers de ítems y se comprueba si el primer `hit.collider` impactado posee el tag `"Player"`. Si hay una pared delante, el Raycast impacta primero contra la pared y devuelve `false`.

6. **¿Cómo funciona la persistencia de datos entre partidas?**
   `GameManager` lee las claves `"HighScore"`, `"TotalKills"` y `"TotalCajas"` en `Awake()` mediante `PlayerPrefs.GetInt` y las actualiza y guarda en disco con `PlayerPrefs.SetInt` y `PlayerPrefs.Save()` al registrar bajas, puntajes récord y cajas robadas.
