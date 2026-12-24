using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TankOne
{
    /// <summary>
    /// Orchestrates turn-based 2D artillery combat, projectile flights, hit-stop, AI turns, and match rewards.
    /// </summary>
    public class BattleManager : MonoBehaviour
    {
        public event Action OnBattleStateUpdated;
        public event Action<int, int, int> OnMatchEnded; // winnerIndex (0 or 1), coinsEarned, gemsEarned

        public TankController Player1 { get; private set; }
        public TankController Player2 { get; private set; }
        public TankController ActiveTank => ActiveTurnIndex == 0 ? Player1 : Player2;
        public int ActiveTurnIndex { get; private set; }
        public bool IsProjectileInFlight { get; private set; }
        public bool IsMatchOver { get; private set; }
        public GameMode CurrentMode { get; private set; }
        public LevelDefinition CurrentLevel { get; private set; }
        public float MatchElapsedSeconds { get; private set; }

        [Header("Scene References")]
        [SerializeField] private DeformableTerrain terrain;
        [SerializeField] private CameraRigController cameraRig;
        [SerializeField] private AIController aiController;
        [SerializeField] private GameObject battleStageRoot;
        [SerializeField] private SpriteRenderer battleSkyRenderer;

        [SerializeField] private Sprite _projectileSprite;
        [SerializeField] private Sprite _dotSprite;
        [SerializeField] private Sprite[] _levelBackgroundSprites;
        private readonly List<Projectile> _activeProjectiles = new List<Projectile>();

        private float _virtualMoveX;
        private bool _isDraggingAim;
        private Vector2 _dragStartWorld;

        public void ConfigureReferences(
            DeformableTerrain t,
            CameraRigController rig,
            AIController ai,
            GameObject stageRoot,
            Sprite projectileSprite,
            Sprite dotSprite,
            SpriteRenderer skyRenderer = null,
            Sprite[] levelBgSprites = null)
        {
            terrain = t;
            cameraRig = rig;
            aiController = ai;
            battleStageRoot = stageRoot;
            _projectileSprite = projectileSprite;
            _dotSprite = dotSprite;
            battleSkyRenderer = skyRenderer;
            _levelBackgroundSprites = levelBgSprites;
        }

        public void SetVirtualMoveInput(float x) => _virtualMoveX = Mathf.Clamp(x, -1f, 1f);

        public void StartMatch(GameMode mode, TankDefinition p1Def, TankDefinition p2Def,
            Sprite p1Body, Sprite p1Turret, Sprite p2Body, Sprite p2Turret, LevelDefinition levelDef = null)
        {
            CleanupMatch();

            CurrentMode = mode;
            CurrentLevel = levelDef;
            IsMatchOver = false;
            IsProjectileInFlight = false;
            MatchElapsedSeconds = 0f;

            if (aiController != null) aiController.ResetForMatch();
            if (battleStageRoot != null) battleStageRoot.SetActive(true);

            int seed = levelDef != null ? levelDef.LevelNumber * 17 : UnityEngine.Random.Range(0, 100);
            terrain.GenerateHills(seed);

            int totalBgs = _levelBackgroundSprites != null && _levelBackgroundSprites.Length > 0
                ? _levelBackgroundSprites.Length
                : 1;
            int bgIdx = levelDef != null
                ? (levelDef.LevelNumber - 1) % totalBgs
                : UnityEngine.Random.Range(0, totalBgs);

            if (battleSkyRenderer != null && _levelBackgroundSprites != null && bgIdx < _levelBackgroundSprites.Length && _levelBackgroundSprites[bgIdx] != null)
            {
                battleSkyRenderer.sprite = _levelBackgroundSprites[bgIdx];
                // Subtle atmospheric shift for levels beyond the first 10
                int cycle = levelDef != null ? (levelDef.LevelNumber - 1) / totalBgs : 0;
                battleSkyRenderer.color = cycle == 0
                    ? TankPalette.White
                    : Color.Lerp(TankPalette.White, TankPalette.AccentCyan, Mathf.Min(0.35f, cycle * 0.15f));
            }

            int palIdx = (levelDef != null ? levelDef.LevelNumber - 1 : bgIdx) % TankPalette.LevelGrassColors.Length;
            terrain.SetBiomeColors(TankPalette.LevelGrassColors[palIdx], TankPalette.LevelSoilTints[palIdx]);

            Player1 = SpawnTank(0, p1Def, p1Body, p1Turret, -9.2f, 1);

            if (mode == GameMode.VsComputer && levelDef != null)
            {
                float bossScale = levelDef.IsBoss ? 1.38f : 1f;
                Player2 = SpawnTank(1, p2Def, p2Body, p2Turret, 9.2f, -1,
                    levelDef.EnemyHp, levelDef.EnemyPowerMultiplier, bossScale, levelDef.IsBoss);
            }
            else
            {
                Player2 = SpawnTank(1, p2Def, p2Body, p2Turret, 9.2f, -1);
            }

            ActiveTurnIndex = 0;
            BeginTurn(0);
            OnBattleStateUpdated?.Invoke();
        }

        public void CleanupMatch()
        {
            StopAllCoroutines();
            if (aiController != null) aiController.StopAllCoroutines();

            foreach (var p in _activeProjectiles)
            {
                if (p != null) Destroy(p.gameObject);
            }
            _activeProjectiles.Clear();

            if (Player1 != null) Destroy(Player1.gameObject);
            if (Player2 != null) Destroy(Player2.gameObject);
            Player1 = null;
            Player2 = null;
            SoundManager.Instance?.SetEngineRunning(false);
        }

        private TankController SpawnTank(
            int index, TankDefinition def, Sprite body, Sprite turret, float x, int facing,
            int hpOverride = -1, float powerMultOverride = -1f, float visualScale = 1f, bool isBoss = false)
        {
            var go = new GameObject($"Tank_P{index + 1}_{def.Id}");
            go.transform.SetParent(battleStageRoot != null ? battleStageRoot.transform : null);
            var tc = go.AddComponent<TankController>();
            tc.Setup(index, def, body, turret, _dotSprite, terrain, x, facing, hpOverride, powerMultOverride, visualScale, isBoss);
            return tc;
        }

        private void BeginTurn(int turnIndex)
        {
            if (IsMatchOver) return;
            ActiveTurnIndex = turnIndex;
            IsProjectileInFlight = false;

            Player1?.SetTurnActive(turnIndex == 0);
            Player2?.SetTurnActive(turnIndex == 1);
            ActiveTank?.EnsureValidWeaponSelected();

            cameraRig?.SetBattleOverview();
            OnBattleStateUpdated?.Invoke();

            if (CurrentMode == GameMode.VsComputer && ActiveTurnIndex == 1)
            {
                float jitter = CurrentLevel != null ? CurrentLevel.AimJitterDeg : 3.2f;
                bool isBoss = CurrentLevel != null && CurrentLevel.IsBoss;
                StartCoroutine(aiController.ExecuteTurn(Player2, Player1, terrain, jitter, isBoss, FireActiveTank));
            }
        }

        private void Update()
        {
            if (IsMatchOver || Player1 == null || Player2 == null) return;
            if (Time.timeScale <= 0.01f) return;

            MatchElapsedSeconds += Time.deltaTime;

            // Keep tanks grounded when craters carve beneath them
            Player1.SnapToTerrain(Player1.transform.position.x);
            Player2.SnapToTerrain(Player2.transform.position.x);

            if (IsProjectileInFlight) return;
            if (CurrentMode == GameMode.VsComputer && ActiveTurnIndex == 1) return;

            HandleHumanInput();
        }

        private void HandleHumanInput()
        {
            var tank = ActiveTank;
            if (tank == null || tank.IsDead) return;

            float moveX = _virtualMoveX;
            float angleDelta = 0f;
            float powerDelta = 0f;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveX = -1f;
                else if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveX = 1f;

                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) angleDelta += 46f * Time.deltaTime;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) angleDelta -= 46f * Time.deltaTime;

                if (kb.eKey.isPressed) powerDelta += 45f * Time.deltaTime;
                if (kb.qKey.isPressed) powerDelta -= 45f * Time.deltaTime;

                if (kb.tabKey.wasPressedThisFrame)
                {
                    CycleActiveWeapon();
                }

                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    FireActiveTank();
                    return;
                }
            }

            if (Mathf.Abs(moveX) > 0.05f)
            {
                tank.MoveHorizontal(moveX, Time.deltaTime);
                OnBattleStateUpdated?.Invoke();
            }
            else
            {
                tank.StopEngineSound();
            }

            if (Mathf.Abs(angleDelta) > 0.001f || Mathf.Abs(powerDelta) > 0.001f)
            {
                tank.AdjustAim(angleDelta, powerDelta);
            }

            // Direct touch or mouse drag aiming on the playfield (ignoring HUD elements & bottom control band)
            Vector2 pointerScreenPos = Vector2.zero;
            bool pointerDown = false;
            bool pointerHeld = false;
            bool pointerUp = false;
            int pointerId = -1;

            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                pointerScreenPos = touch.primaryTouch.position.ReadValue();
                pointerDown = touch.primaryTouch.press.wasPressedThisFrame;
                pointerHeld = touch.primaryTouch.press.isPressed;
                pointerUp = touch.primaryTouch.press.wasReleasedThisFrame;
                pointerId = touch.primaryTouch.touchId.ReadValue();
            }
            else if (touch != null && touch.primaryTouch.press.wasReleasedThisFrame)
            {
                pointerUp = true;
            }
            else
            {
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    pointerScreenPos = mouse.position.ReadValue();
                    pointerDown = mouse.leftButton.wasPressedThisFrame;
                    pointerHeld = mouse.leftButton.isPressed;
                    pointerUp = mouse.leftButton.wasReleasedThisFrame;
                }
            }

            if (Camera.main != null)
            {
                bool overUi = EventSystem.current != null && (pointerId >= 0
                    ? EventSystem.current.IsPointerOverGameObject(pointerId)
                    : EventSystem.current.IsPointerOverGameObject());

                if (pointerDown && !overUi && pointerScreenPos.y > Screen.height * 0.25f && pointerScreenPos.y < Screen.height * 0.85f)
                {
                    _isDraggingAim = true;
                    _dragStartWorld = Camera.main.ScreenToWorldPoint(pointerScreenPos);
                }
                else if (_isDraggingAim && pointerHeld)
                {
                    Vector2 cur = Camera.main.ScreenToWorldPoint(pointerScreenPos);
                    Vector2 delta = cur - _dragStartWorld;
                    if (delta.sqrMagnitude > 0.08f) tank.SetAimFromDragVector(delta);
                }
                else if (_isDraggingAim && pointerUp)
                {
                    _isDraggingAim = false;
                }
            }
        }

        public void CycleActiveWeapon()
        {
            if (IsProjectileInFlight || IsMatchOver) return;
            if (CurrentMode == GameMode.VsComputer && ActiveTurnIndex == 1) return;
            ActiveTank?.CycleWeapon();
            SoundManager.Instance?.PlayClick();
            OnBattleStateUpdated?.Invoke();
        }

        public void AimFromJoystick(Vector2 dir)
        {
            if (IsProjectileInFlight || IsMatchOver || ActiveTank == null) return;
            if (CurrentMode == GameMode.VsComputer && ActiveTurnIndex == 1) return;
            if (dir.sqrMagnitude < 0.04f) return;

            if (dir.x > 0.15f) ActiveTank.SetFacing(1);
            else if (dir.x < -0.15f) ActiveTank.SetFacing(-1);

            float angle = Mathf.Atan2(dir.y, Mathf.Max(0.05f, Mathf.Abs(dir.x))) * Mathf.Rad2Deg;
            float power = Mathf.Lerp(20f, 100f, Mathf.Clamp01(dir.magnitude));
            ActiveTank.SetAimDirect(angle, power);
        }

        public void FireActiveTank()
        {
            if (IsProjectileInFlight || IsMatchOver) return;
            var tank = ActiveTank;
            if (tank == null || tank.IsDead) return;

            if (!tank.ConsumeCurrentWeaponAmmo()) return;

            tank.StopEngineSound();
            IsProjectileInFlight = true;
            tank.SetTurnActive(false);

            var weapon = tank.CurrentWeapon;
            float powerMult = tank.PowerMultiplier;
            Vector2 muzzle = tank.GetMuzzleWorldPosition();

            tank.PlayFireRecoil();
            VfxManager.Instance?.SpawnMuzzleFlash(muzzle, tank.FacingDir > 0 ? tank.ElevationDeg : 180f - tank.ElevationDeg);
            SoundManager.Instance?.PlayFire(weapon.Id == "Heavy" ? 0.8f : 1.0f);
            cameraRig?.TriggerExplosionShake(0.28f);

            int count = Mathf.Max(1, weapon.ProjectileCount);
            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * 0.5f) * weapon.SpreadAngleDeg;
                Vector2 vel = tank.GetLaunchVelocity(offset);
                SpawnProjectile(muzzle, vel, weapon, powerMult, tank, false);
            }

            if (_activeProjectiles.Count > 0)
                cameraRig?.FollowTransform(_activeProjectiles[0].transform, 7.2f);

            OnBattleStateUpdated?.Invoke();
        }

        private void SpawnProjectile(Vector2 pos, Vector2 vel, WeaponDefinition weapon, float powerMult, TankController owner, bool isSub)
        {
            var go = new GameObject($"Proj_{weapon.Id}");
            go.transform.SetParent(battleStageRoot != null ? battleStageRoot.transform : null);
            var proj = go.AddComponent<Projectile>();
            proj.Initialize(pos, vel, weapon, powerMult, owner, terrain, new[] { Player1, Player2 }, _projectileSprite, isSub, HandleProjectileImpact);
            _activeProjectiles.Add(proj);
        }

        private void HandleProjectileImpact(Projectile proj, Vector2 impactPos, bool spawnedCluster)
        {
            _activeProjectiles.Remove(proj);

            if (spawnedCluster)
            {
                // Spawn 3 sub-bomblets fanning out
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 subVel = new Vector2(i * 3.2f, 3.5f);
                    SpawnProjectile(impactPos, subVel, proj.GetComponent<Projectile>() != null ? ActiveTank.CurrentWeapon : GameData.Weapons[0],
                        ActiveTank.PowerMultiplier, ActiveTank, true);
                }
            }
            else if (ActiveTank != null && ActiveTank.CurrentWeapon.IsAirStrike && !proj.name.Contains("SubStrike"))
            {
                // Spawn 2 follow-up barrage shells from above!
                for (int i = -1; i <= 1; i += 2)
                {
                    var go = new GameObject("Proj_SubStrike");
                    go.transform.SetParent(battleStageRoot != null ? battleStageRoot.transform : null);
                    var p = go.AddComponent<Projectile>();
                    p.Initialize(
                        new Vector2(impactPos.x + i * 1.15f, 9.5f),
                        new Vector2(0f, -11f),
                        ActiveTank.CurrentWeapon,
                        ActiveTank.PowerMultiplier,
                        ActiveTank,
                        terrain,
                        new[] { Player1, Player2 },
                        _projectileSprite,
                        true,
                        HandleProjectileImpact
                    );
                    _activeProjectiles.Add(p);
                }
            }
            else
            {
                cameraRig?.TriggerExplosionShake(0.65f);
                StartCoroutine(HitStopRoutine());
            }

            OnBattleStateUpdated?.Invoke();

            if (_activeProjectiles.Count == 0)
            {
                StartCoroutine(ResolveTurnAfterImpact());
            }
            else if (_activeProjectiles[0] != null)
            {
                cameraRig?.FollowTransform(_activeProjectiles[0].transform, 7.2f);
            }
        }

        private IEnumerator HitStopRoutine()
        {
            if (Time.timeScale <= 0.01f) yield break;
            Time.timeScale = 0.06f;
            yield return new WaitForSecondsRealtime(0.055f);
            if (!IsMatchOver && Time.timeScale > 0.01f) Time.timeScale = 1f;
        }

        private IEnumerator ResolveTurnAfterImpact()
        {
            yield return new WaitForSeconds(0.55f);
            if (IsMatchOver) yield break;

            if (Player1.IsDead || Player2.IsDead)
            {
                IsMatchOver = true;
                int winner = Player2.IsDead ? 0 : 1;
                int coins;
                int gems;

                if (CurrentMode == GameMode.VsComputer && CurrentLevel != null)
                {
                    if (winner == 0)
                    {
                        GameData.MarkLevelCleared(CurrentLevel.LevelNumber);
                        coins = CurrentLevel.RewardCoins;
                        gems = CurrentLevel.RewardGems;
                    }
                    else
                    {
                        coins = 15;
                        gems = 2;
                    }
                }
                else
                {
                    coins = winner == 0 ? 60 : 20;
                    gems = winner == 0 ? 10 : 3;
                }

                GameData.Coins += coins;
                GameData.Gems += gems;
                VfxManager.Instance?.SpawnVictoryConfetti(winner == 0 ? Player1.HitCenter : Player2.HitCenter);
                OnMatchEnded?.Invoke(winner, coins, gems);
                yield break;
            }

            int next = ActiveTurnIndex == 0 ? 1 : 0;
            BeginTurn(next);
        }
    }
}
