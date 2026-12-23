COIN BRAWLER - Unity Final Project ("Intro to Unity Engine", University of Haifa)
==============================================================================
Students: ____________________ , ____________________
Unity 6000.3.27f1 (Unity 6.3 LTS), 2D URP. Game type: Platformer + Combat + Time-based (Hard).

HOW TO RUN
----------
- Editor: open Assets/Scenes/MainMenu.unity and press Play.
- Packaged build: Builds/Windows/CoinBrawler.exe (made with Tools > Final Project > Build Windows Game).
- Tools > Final Project > Build Everything rebuilds the scenes, prefabs, animations and difficulty
  assets from code (FinalProjectBuilder.cs). Stop Play mode before using it.

GAME RULES
----------
Goal: knock out every enemy of the level.

1. Coins = health. Every coin adds its value to your health.
2. A spiked wall chases you while you collect coins. If it touches you - Game Over.
   It waits 3 seconds at the start and after every fight, then keeps coming.
3. Fights: when you enter an arena the gate closes behind you and the camera locks on the arena.
   - Enemy health  = a multiplier x YOUR health when the fight starts (x0.5 ... x3).
   - Your punch    = 1/3 of your health at the fight start (an x1 enemy falls after 3 punches).
   - Enemy punches that knock you out: Easy 4, Medium 3, Hard 2, plus 1 for every extra
     "starting health" you collected, up to double.
     Example - Medium (starting health 150): enter with 210 -> 3 hits, 450 -> 5, 900 -> 6 (max).
     The fight banner shows "You can take N hits".
   - A yellow "!" above an enemy means it is about to attack. The attack can't be interrupted -
     jump away or step back. Each enemy waits a full cooldown before its first attack.
   - Your health carries over to the next stage.
4. After the knockout the right gate opens and the next coin section begins.
5. The last enemy of every level is the Boss (Bringer of Death). Every few seconds it casts a spell:
   a red mark blinks on the ground where you stand, then a dark hand strikes there - move away!
6. Coin combo: coins collected quickly one after another give bonus health
   (2nd coin +25%, 3rd +50% ... up to +100%).
7. Spiked sticks: some coins sit right above a stick. Medium: 1 stick before enemies 1-3,
   2 before enemies 4-5, then every third coin. Hard: from the 5th enemy.
   Jump right over the stick to grab the coin - touching a stick is Game Over.
8. Tutorial hints appear before the first obstacle of each kind (jump, duck, stick, arena).
9. When the next enemy hit would knock you out, the screen edges pulse red with a heartbeat.

DIFFICULTIES (ScriptableObjects in Assets/Settings/Difficulty)
--------------------------------------------------------------
Easy    start 100 health (no spiked sticks). 7 enemies (x0.8, 0.9, 0.95, 1, 1.1, 1.2, 1.2).
        7 coins worth 5-20 before each enemy (none between enemy 6 and 7). Coins on the ground.
Medium  start 150 health. 10 enemies (x1.1 ... x2.0). 10 coins worth 20-30, most in the air - jump (W),
        every third one on the floor.
Hard    start 200 health. Crates (jump) and spike bars (duck under), coins above / under them,
        always two free spaces after a spike bar,
        10 coins worth 25-40. Time limit chosen in the menu:
        5 min = 12 enemies, 6 min = 14, 7 min = 15 (x0.5-0.9, x1.2-2.0, then up to x3).
        Time runs out = Game Over.

ENEMIES (Prefab Variants of Enemy_Base)
---------------------------------------
Every difficulty has its own enemy types (DifficultySettings > Enemy Tiers):
Easy    Enemy_Weak (below x1), Enemy_Normal (up to x1.5) - Star Boy
Medium  Enemy_LightBandit (up to x1.5) - Bandit, Enemy_Hero (above) - Martial Hero
Hard    Enemy_LightBandit (below x1), Enemy_HeavyBandit (up to x1.5), Enemy_Knight (above) - Hero Knight
All     Enemy_Boss (last enemy) - Bringer of Death
Tools > Final Project > Preview Enemies shows all of them side by side.
The Asset Store characters use Animator Override Controllers of the same enemy Animator
(Idle / Walk / Punch / Hurt / Die), so the enemy code is shared by all of them.

CONTROLS
--------
A / D        move
W            jump
S            duck (hold)
Left Mouse   punch
Esc          pause (or the II button, top right). MENU button = back to the main menu.

USER INTERFACE
--------------
Main menu (difficulty, Hard time limit, How to Play, Settings with music / SFX volume, best scores),
HUD (health bar, coins, enemies defeated, timer, wall warning, controls bar), fight banners,
pause menu, win / lose screen with statistics and a best score saved with PlayerPrefs.

COURSE TOPICS USED
------------------
- Input System (Keyboard / Mouse)
- Prefabs and Prefab Variants, ScriptableObjects (difficulty settings)
- Colliders, Triggers, Rigidbody 2D physics, Physics Material (no friction)
- Physics Queries: Raycast ground check and Collider.Cast stand-up check, filtered by a Layer Mask
- Animator, Animation Events (swing sounds), keyframed animations (player jump / duck / hurt / die)
- Coroutines (gates, damage flash, attack warning, result screen fade, banner pop)
- Delegates and Events (Coin.Collected, Enemy.Defeated, Health.HealthChanged, GameStateChanged ...)
- Particle System + Particle Spawner (coin burst, hit sparks, wall dust)
- Audio Manager singleton (DontDestroyOnLoad, PlayOneShot, music per game state, volume settings)
- UI (Canvas, TextMeshPro, buttons, sliders), URP post-processing (Volume)
- Game feel: hit-stop on every hit, scene fade transitions, camera shake, floating numbers

CODE STRUCTURE (Assets/Scripts)
-------------------------------
Core      GameManager (game state only), ScoreTracker, GameTimer, Health, PunchHitbox, DamageFlash,
          Tags, Layers, SceneNames, AnimationNames, SaveData, GameSession, UtilityFunctions
Player    Player
Enemy     Enemy, EnemyAttack, EnemyAttackRange, AttackWarning, EnemySpawner, BossSpecialAttack, SpellStrike
Level     LevelBuilder, FightController, FightArena, ArenaGate, ChasingWall, Coin, CoinCombo,
          DeadlyObstacle, HintTrigger
Camera    CameraController, ParallaxLayer
Effects   EffectsManager, ParticleSpawner, FloatingText, HitStop
Audio     AudioManager, GameMusic, ButtonClickSound, AnimationEventReceiver
UI        HUDController, HealthBar, PauseMenu, ResultScreen, FightBanner, WallWarning, MainMenu,
          SceneFader, HintDisplay, LowHealthWarning
Settings  DifficultySettings
Editor    FinalProjectBuilder (Tools > Final Project menu)
Rules kept from the previous feedback: tags only from Tags, game state only in GameManager,
score only in ScoreTracker, null checks for every Inspector reference and array, short functions.

PROJECT FOLDERS
---------------
Assets/Animations, Art (Generated sprites, Materials), Audio, Editor, Prefabs, Scenes, Scripts,
Settings, TextMesh Pro, ThirdParty

CREDITS
-------
- Martial Hero - Luiz Melo (Unity Asset Store, CC0)
- Bringer Of Death (free) - Clembod (Unity Asset Store)
- Bandits - Pixel Art, Hero Knight - Pixel Art - Sven Thole (Unity Asset Store)
- Axel - Pixel Character, Star Boy (NovaDevs) - from Assignment 02
- Coins, wall, obstacles, backgrounds, icons, music and sound effects were generated for this project.
