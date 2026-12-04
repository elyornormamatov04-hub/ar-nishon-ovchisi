using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ARTargetHunter
{
    public enum GameState { Scanning, Placing, Briefing, Countdown, Playing, Paused, Won, Lost }

    /// <summary>
    /// Controls one play session in the AR scene:
    ///   Scanning (find a horizontal surface) → Placing (tap to place arena) → Briefing → Countdown
    ///   → Playing (shoot, timer, lives) ⇄ Paused → Won / Lost → Next level / Retry / Menu.
    /// Holds score, timer, lives and objective progress, and reacts to events from arena objects.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; }
        public bool IsPlaying => State == GameState.Playing;
        public float ArenaScale { get; private set; } = 0.6f;

        public LevelDefinition Level { get; private set; }
        public int LevelIndex { get; private set; }

        // Session statistics
        public int Score { get; private set; }
        public int Lives { get; private set; }
        public float TimeLeft { get; private set; }
        public int TargetsDestroyed { get; private set; }
        public int RequiredTargets { get; private set; }
        public int CharactersDefeated { get; private set; }
        public int RequiredCharacters { get; private set; }
        public int DronesDestroyed { get; private set; }
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int Combo { get; private set; }
        public int CoinsCollected { get; private set; }

        ARContext ar;
        GameUI ui;
        PlacementReticle reticle;
        Transform arenaRoot, content;
        LevelSpawner spawner;
        readonly List<GameObject> drones = new List<GameObject>();
        float droneTimer, lastFireTime;
        int attempt;

        const float FireCooldown = 0.2f;

        void Awake() { Instance = this; }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            ar = ARContext.Instance;
            LevelIndex = Mathf.Clamp(GameSession.LevelIndex, 0, LevelCatalog.Count - 1);
            Level = LevelCatalog.Get(LevelIndex);
            reticle = PlacementReticle.Create();
            ui = GameUI.Create(this);
            SetState(GameState.Scanning);
        }

        // ------------------------------------------------------------------ main loop

        void Update()
        {
            if (InputAdapter.BackPressed) HandleBack();

            switch (State)
            {
                case GameState.Scanning:
                    ui.SetStatus(ar.StatusText);
                    if (ar.IsTracking && ar.HasHorizontalPlane) SetState(GameState.Placing);
                    break;

                case GameState.Placing:
                    reticle.SetRadius(GameSettings.ArenaScale);
                    reticle.Tick(ar);
                    ui.SetPlacementValid(reticle.HasPose);
                    if (reticle.HasPose && InputAdapter.TryGetWorldTap(out _)) PlaceArena();
                    break;

                case GameState.Playing:
                    TickPlaying();
                    break;
            }
        }

        void TickPlaying()
        {
            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                Lose("VAQT TUGADI!");
                return;
            }

            // Drone waves
            if (Level.dronesToDestroy > 0)
            {
                drones.RemoveAll(d => d == null);
                int stillNeeded = Level.dronesToDestroy - DronesDestroyed;
                droneTimer -= Time.deltaTime;
                if (droneTimer <= 0f && drones.Count < Level.maxDronesAlive && drones.Count < stillNeeded)
                {
                    drones.Add(spawner.SpawnDrone(Level));
                    droneTimer = Level.droneSpawnInterval;
                }
            }

            // Shooting: every new touch that is not on a button fires a projectile.
            foreach (var p in InputAdapter.Pointers)
                if (p.phase == PointerPhase.Began && !InputAdapter.IsOverUI(p.position))
                    Fire(p.position);

            ui.UpdateHud();
        }

        void HandleBack()
        {
            switch (State)
            {
                case GameState.Playing: Pause(); break;
                case GameState.Paused: Resume(); break;
                case GameState.Scanning:
                case GameState.Placing:
                case GameState.Briefing:
                case GameState.Won:
                case GameState.Lost: ExitToMenu(); break;
            }
        }

        void SetState(GameState s)
        {
            State = s;
            reticle.gameObject.SetActive(s == GameState.Placing);
            ar.ForcePlaneVisuals = s == GameState.Scanning || s == GameState.Placing;
            ui.OnStateChanged(s);
        }

        // ------------------------------------------------------------------ placement

        /// <summary>Called by the PLACE button or a tap while a valid surface is under the reticle.</summary>
        public void PlaceArena()
        {
            if (State != GameState.Placing || !reticle.HasPose) return;
            ArenaScale = GameSettings.ArenaScale;
            if (arenaRoot == null)
            {
                arenaRoot = new GameObject("Arena").transform;
                var platform = ModelFactory.Build(ModelId.ArenaPlatform);
                platform.transform.SetParent(arenaRoot, false);
                content = new GameObject("Content").transform;
                content.SetParent(arenaRoot, false);
                spawner = new LevelSpawner(content);
            }
            arenaRoot.gameObject.SetActive(true);
            arenaRoot.SetPositionAndRotation(reticle.Pose.position, reticle.Pose.rotation);
            arenaRoot.localScale = Vector3.one * ArenaScale;
            var platformTr = arenaRoot.GetChild(0);
            if (!platformTr.TryGetComponent<PopIn>(out _)) platformTr.gameObject.AddComponent<PopIn>();
            SoundManager.Play(Sfx.Place);
            Haptics.Pulse(40);
            SetState(GameState.Briefing);
        }

        /// <summary>Lets the player move the arena to a new spot (from briefing or pause).</summary>
        public void Reposition()
        {
            Time.timeScale = 1f;
            spawner?.Clear();
            drones.Clear();
            if (arenaRoot != null) arenaRoot.gameObject.SetActive(false);
            SetState(ar.HasHorizontalPlane ? GameState.Placing : GameState.Scanning);
        }

        // ------------------------------------------------------------------ level flow

        /// <summary>Spawns the level content and starts the 3-2-1 countdown.</summary>
        public void StartLevel()
        {
            Time.timeScale = 1f;
            attempt++;
            Score = 0; Shots = 0; Hits = 0; Combo = 0; CoinsCollected = 0;
            TargetsDestroyed = 0; DronesDestroyed = 0; CharactersDefeated = 0; Rank = 0;
            Lives = Level.lives;
            TimeLeft = Level.timeLimit;
            droneTimer = 2.5f;
            drones.Clear();
            spawner.Spawn(Level, attempt);
            RequiredTargets = 0; RequiredCharacters = 0;
            foreach (var o in content.GetComponentsInChildren<ArenaObject>())
            {
                if (o.kind == ArenaKind.Target) RequiredTargets++;
                else if (o.kind == ArenaKind.Character) RequiredCharacters++;
            }
            StopAllCoroutines();
            StartCoroutine(Countdown());
        }

        IEnumerator Countdown()
        {
            SetState(GameState.Countdown);
            for (int i = 3; i >= 1; i--)
            {
                ui.ShowCountdown(i.ToString());
                SoundManager.Play(Sfx.Countdown);
                yield return new WaitForSeconds(0.8f);
            }
            ui.ShowCountdown("OLG'A!");
            SoundManager.Play(Sfx.Go);
            SetState(GameState.Playing);
            yield return new WaitForSeconds(0.6f);
            ui.ShowCountdown(null);
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        // Auto-pause when the app goes to the background (call, home button).
        void OnApplicationPause(bool paused) { if (paused) Pause(); }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            if (arenaRoot == null || !arenaRoot.gameObject.activeSelf) { Reposition(); return; }
            StartLevel();
        }

        public bool HasNextLevel => LevelIndex + 1 < LevelCatalog.Count;

        public void NextLevel()
        {
            if (!HasNextLevel) { ExitToMenu(); return; }
            LevelIndex++;
            GameSession.LevelIndex = LevelIndex;
            Level = LevelCatalog.Get(LevelIndex);
            spawner?.Clear();
            drones.Clear();
            SetState(GameState.Briefing);
        }

        public void ExitToMenu()
        {
            Time.timeScale = 1f;
            SceneFlow.Load(SceneNames.MainMenu);
        }

        public void TakeScreenshot() => ScreenshotService.Capture(msg => ui.ShowToast(msg));

        // ------------------------------------------------------------------ shooting

        void Fire(Vector2 screenPos)
        {
            if (Time.time - lastFireTime < FireCooldown) return;
            var cam = ar.Cam;
            if (cam == null) return;
            lastFireTime = Time.time;
            Shots++;

            // Crosshair mode: the player aims by moving the phone, every tap fires at the screen centre.
            if (GameSettings.Aim == AimMode.Crosshair) screenPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var ray = cam.ScreenPointToRay(screenPos);
            var spawn = cam.transform.position + ray.direction * 0.06f - cam.transform.up * 0.02f;
            float speed = 2.8f + 2.2f * ArenaScale;   // m/s
            float gravity = 2.0f * ArenaScale;        // m/s², gives a visible arc
            // Aim point: what the player touched (or 2 m ahead); compensate for the spawn offset and gravity.
            Vector3 aim = Physics.Raycast(ray, out var hit, 10f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point : ray.origin + ray.direction * 2f;
            var to = aim - spawn;
            float t = to.magnitude / speed;
            var velocity = to / t + Vector3.up * (0.5f * gravity * t);
            Projectile.Spawn(spawn, velocity, gravity, 0.025f * Mathf.Max(0.5f, ArenaScale), 0.25f * ArenaScale);

            SoundManager.Play(Sfx.Shoot, 0.8f, Random.Range(0.95f, 1.05f));
            Haptics.Pulse(15);
            ui.OnFired();
        }

        // ------------------------------------------------------------------ events from arena objects

        float Multiplier => 1f + Mathf.Min(Mathf.Max(Combo - 1, 0), 4) * 0.25f;

        void AddScore(int basePoints, Vector3 at, Color color)
        {
            int pts = Mathf.RoundToInt(basePoints * Multiplier);
            Score += pts;
            string extra = Combo >= 2 ? $"\nx{Multiplier:0.##}" : "";
            Effects.FloatingText(at + Vector3.up * 0.1f * ArenaScale, $"+{pts}{extra}", color, ArenaScale);
        }

        public void OnTargetDestroyed(ArenaObject obj, Vector3 at)
        {
            if (!IsPlaying) return;
            Combo++;
            TargetsDestroyed++;
            AddScore(obj.moving ? 150 : 100, at, obj.moving ? Palette.Gold : UITheme.Success);
            SoundManager.Play(Sfx.Hit, 1f, 1f + Mathf.Min(Combo, 6) * 0.05f);
            Haptics.Pulse(25);
            CheckWin();
        }

        public void OnCharacterDefeated(ArenaObject obj, Vector3 at, bool fell)
        {
            if (!IsPlaying) return;
            Combo++;
            CharactersDefeated++;
            AddScore(fell ? 200 : 150, at, new Color(0.45f, 1f, 0.4f));
            SoundManager.Play(fell ? Sfx.Explosion : Sfx.Hit, fell ? 0.6f : 1f, 1.2f);
            Haptics.Pulse(30);
            if (fell) ui.ShowToast("Jonzot qal'adan yiqildi!");
            CheckWin();
        }

        public void OnArmorHit(ArenaObject obj, Vector3 at)
        {
            if (!IsPlaying) return;
            Score += 25;
            Effects.FloatingText(at + Vector3.up * 0.1f * ArenaScale, "ZIRH!", new Color(0.8f, 0.85f, 1f), ArenaScale);
            SoundManager.Play(Sfx.Block, 1f, 1.3f);
        }

        public void OnDroneDestroyed(ArenaObject obj, Vector3 at)
        {
            if (!IsPlaying) return;
            Combo++;
            DronesDestroyed = Mathf.Min(DronesDestroyed + 1, Level.dronesToDestroy);
            AddScore(200, at, Palette.Magenta);
            SoundManager.Play(Sfx.Explosion, 0.7f, 1.3f);
            Haptics.Pulse(35);
            CheckWin();
        }

        public void OnCoinCollected(ArenaObject obj, Vector3 at)
        {
            if (!IsPlaying) return;
            CoinsCollected++;
            TimeLeft += 3f;
            AddScore(50, at, Palette.Gold);
            Effects.FloatingText(at + Vector3.up * 0.22f * ArenaScale, "+3s", UITheme.Primary, ArenaScale);
            SoundManager.Play(Sfx.Coin);
        }

        public void OnHeartCollected(ArenaObject obj, Vector3 at)
        {
            if (!IsPlaying) return;
            Lives = Mathf.Min(Lives + 1, 5);
            Effects.FloatingText(at + Vector3.up * 0.1f * ArenaScale, "+1 LIFE", new Color(1f, 0.4f, 0.5f), ArenaScale);
            SoundManager.Play(Sfx.PowerUp);
            ui.ShowToast("Qo'shimcha hayot!");
        }

        public void OnBombHit(ArenaObject obj, Vector3 at)
        {
            SoundManager.Play(Sfx.Explosion);
            if (IsPlaying) LoseLife("BUM! Bombaga tegdingiz");
        }

        public void OnCoreReached(DroneAI drone)
        {
            SoundManager.Play(Sfx.Explosion, 0.8f, 0.8f);
            if (IsPlaying) LoseLife("Dron kristallga yetib keldi!");
        }

        public void OnShotBlocked(Vector3 at) => SoundManager.Play(Sfx.Block, 0.7f);

        public void OnProjectileFinished(bool scoringHit)
        {
            if (scoringHit) Hits++;
            else Combo = 0;
        }

        void LoseLife(string reason)
        {
            Lives--;
            Combo = 0;
            SoundManager.Play(Sfx.LifeLost);
            Haptics.Pulse(250);
            ui.FlashDamage();
            ui.ShowToast(reason);
            if (Lives <= 0) Lose("HAYOTLAR TUGADI");
        }

        void CheckWin()
        {
            if (TargetsDestroyed >= RequiredTargets && CharactersDefeated >= RequiredCharacters &&
                DronesDestroyed >= Level.dronesToDestroy) Win();
        }

        // ------------------------------------------------------------------ results

        public int Stars { get; private set; }
        public int TimeBonus { get; private set; }
        public int LivesBonus { get; private set; }
        public bool NewBest { get; private set; }
        public string EndReason { get; private set; }
        /// <summary>Place in the local leaderboard (1-5), or 0 if the score did not make it.</summary>
        public int Rank { get; private set; }

        public int Accuracy => Shots == 0 ? 0 : Mathf.RoundToInt(100f * Hits / Shots);

        void Win()
        {
            if (State != GameState.Playing) return;
            TimeBonus = Mathf.RoundToInt(TimeLeft) * 10;
            LivesBonus = Lives * 100;
            Score += TimeBonus + LivesBonus;
            Stars = 1 + (Lives >= Level.lives ? 1 : 0) + (TimeLeft >= Level.timeLimit * 0.3f ? 1 : 0);
            EndReason = "Barcha vazifalar bajarildi!";
            NewBest = ProgressStore.RecordResult(LevelIndex, Score, Stars, true);
            Rank = ProgressStore.AddToBoard(LevelIndex, Score, Stars);
            SetState(GameState.Won);
            SoundManager.Play(Sfx.Victory);
            Haptics.Pulse(80);
        }

        void Lose(string reason)
        {
            if (State != GameState.Playing) return;
            TimeBonus = 0; LivesBonus = 0; Stars = 0;
            EndReason = reason;
            NewBest = ProgressStore.RecordResult(LevelIndex, Score, 0, false);
            Rank = ProgressStore.AddToBoard(LevelIndex, Score, 0);
            SetState(GameState.Lost);
            SoundManager.Play(Sfx.Defeat);
            Haptics.Pulse(300);
        }
    }
}
