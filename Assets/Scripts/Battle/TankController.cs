using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TankOne
{
    /// <summary>
    /// Controls a battlefield tank: movement along terrain with fuel, turret elevation,
    /// recoil animation, dotted trajectory arc, and weapon ammo tracking.
    /// </summary>
    public class TankController : MonoBehaviour
    {
        public TankDefinition Definition { get; private set; }
        public int PlayerIndex { get; private set; } // 0 = P1, 1 = P2 / AI
        public int MaxHp { get; private set; }
        public int CurrentHp { get; private set; }
        public bool IsDead => CurrentHp <= 0;
        public bool IsBoss { get; private set; }
        public bool IsEnragedBoss => IsBoss && CurrentHp <= MaxHp * 0.5f;
        public float PowerMultiplier { get; private set; } = 1f;

        public float Fuel { get; private set; } = 100f;
        public float Power { get; private set; } = 75f;
        public float ElevationDeg { get; private set; } = 25f; // 0..180 relative to facing direction
        public int FacingDir { get; private set; } = 1; // +1 right, -1 left
        public int SelectedWeaponIndex { get; private set; }

        public Vector2 HitCenter => (Vector2)transform.position + new Vector2(0f, IsBoss ? 0.80f : 0.55f);
        public WeaponDefinition CurrentWeapon => GameData.Weapons[SelectedWeaponIndex];

        private Transform _visualRoot;
        private SpriteRenderer _bodySr;
        private SpriteRenderer _turretSr;
        private Transform _turretPivot;
        private Transform _muzzlePoint;
        private DeformableTerrain _terrain;

        private readonly List<SpriteRenderer> _trajDots = new List<SpriteRenderer>();
        private GameObject _aimReadoutRoot;
        private TextMeshPro _powerText;
        private TextMeshPro _angleText;

        private readonly int[] _ammoCounts = new int[5];
        private Vector3 _baseVisualScale = Vector3.one * 0.42f;
        private bool _isTurnActive;

        public void Setup(
            int playerIndex,
            TankDefinition def,
            Sprite bodySprite,
            Sprite turretSprite,
            Sprite dotSprite,
            DeformableTerrain terrain,
            float spawnX,
            int initialFacing,
            int hpOverride = -1,
            float powerMultOverride = -1f,
            float visualScale = 1f,
            bool isBoss = false)
        {
            PlayerIndex = playerIndex;
            Definition = def;
            _terrain = terrain;
            FacingDir = initialFacing >= 0 ? 1 : -1;
            IsBoss = isBoss;
            _baseVisualScale = Vector3.one * (0.42f * Mathf.Clamp(visualScale, 0.7f, 1.8f));

            MaxHp = hpOverride > 0 ? hpOverride : def.BaseHp;
            CurrentHp = MaxHp;
            PowerMultiplier = powerMultOverride > 0f ? powerMultOverride : GameData.GetEffectivePowerMultiplier(def);
            Fuel = 100f;
            Power = 75f;
            ElevationDeg = 25f;
            SelectedWeaponIndex = 0;

            for (int i = 0; i < GameData.Weapons.Count && i < _ammoCounts.Length; i++)
                _ammoCounts[i] = GameData.Weapons[i].StartingAmmo;

            BuildVisualHierarchy(bodySprite, turretSprite, dotSprite);
            if (IsBoss)
            {
                if (_bodySr != null) _bodySr.color = TankPalette.BossTankTint;
                if (_turretSr != null) _turretSr.color = TankPalette.BossTankTint;
            }
            SnapToTerrain(spawnX);
            SetTurnActive(false);
        }

        public void RefillSpecialAmmo()
        {
            for (int i = 0; i < GameData.Weapons.Count && i < _ammoCounts.Length; i++)
                _ammoCounts[i] = GameData.Weapons[i].StartingAmmo;
        }

        private void BuildVisualHierarchy(Sprite bodySprite, Sprite turretSprite, Sprite dotSprite)
        {
            // Visual root flips X for facing left/right
            var vrGo = new GameObject("VisualRoot");
            vrGo.transform.SetParent(transform, false);
            _visualRoot = vrGo.transform;
            _visualRoot.localScale = new Vector3(_baseVisualScale.x * FacingDir, _baseVisualScale.y, 1f);

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(_visualRoot, false);
            _bodySr = bodyGo.AddComponent<SpriteRenderer>();
            _bodySr.sprite = bodySprite;
            _bodySr.sortingLayerName = "Characters";
            _bodySr.sortingOrder = 10;

            var turretGo = new GameObject("TurretPivot");
            turretGo.transform.SetParent(_visualRoot, false);
            // Position turret pivot flush above hull deck
            turretGo.transform.localPosition = new Vector3(-0.10f, 1.05f, 0f);
            _turretPivot = turretGo.transform;

            _turretSr = turretGo.AddComponent<SpriteRenderer>();
            _turretSr.sprite = turretSprite;
            _turretSr.sortingLayerName = "Characters";
            _turretSr.sortingOrder = 11;

            var muzzleGo = new GameObject("Muzzle");
            muzzleGo.transform.SetParent(_turretPivot, false);
            muzzleGo.transform.localPosition = new Vector3(2.25f, 0.05f, 0f);
            _muzzlePoint = muzzleGo.transform;

            // Trajectory dots (world-space pool parented under tank root)
            var dotsHolder = new GameObject("TrajectoryDots");
            dotsHolder.transform.SetParent(transform, false);
            for (int i = 0; i < 12; i++)
            {
                var dGo = new GameObject($"Dot_{i}");
                dGo.transform.SetParent(dotsHolder.transform, false);
                var dSr = dGo.AddComponent<SpriteRenderer>();
                dSr.sprite = dotSprite;
                dSr.color = TankPalette.TrajectoryDot;
                dSr.sortingLayerName = "VFX";
                dSr.sortingOrder = 18;
                float size = Mathf.Lerp(0.18f, 0.11f, i / 11f);
                dGo.transform.localScale = Vector3.one * size;
                _trajDots.Add(dSr);
            }

            // World-space POWER / ANGLE readout above tank (matching Screenshot 7)
            _aimReadoutRoot = new GameObject("AimReadout");
            _aimReadoutRoot.transform.SetParent(transform, false);
            _aimReadoutRoot.transform.localPosition = new Vector3(0f, 2.0f, -0.1f);

            _powerText = CreateWorldLabel("PowerLabel", _aimReadoutRoot.transform, new Vector3(-1.35f, 0f, 0f));
            _angleText = CreateWorldLabel("AngleLabel", _aimReadoutRoot.transform, new Vector3(1.35f, 0f, 0f));

            UpdateTurretRotation();
        }

        private static TextMeshPro CreateWorldLabel(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.fontSize = 3.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = TankPalette.TextLight;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = TankPalette.TextShadow;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingLayerName = "VFX";
                mr.sortingOrder = 30;
            }
            return tmp;
        }

        public void SetTurnActive(bool active)
        {
            _isTurnActive = active && !IsDead;
            if (_isTurnActive) Fuel = 100f;

            if (_aimReadoutRoot != null) _aimReadoutRoot.SetActive(_isTurnActive);
            foreach (var d in _trajDots)
            {
                if (d != null) d.enabled = _isTurnActive;
            }
            RefreshAimVisuals();
        }

        public void MoveHorizontal(float inputX, float dt)
        {
            if (!_isTurnActive || Fuel <= 0.1f || Mathf.Abs(inputX) < 0.05f)
            {
                SoundManager.Instance?.SetEngineRunning(false);
                return;
            }

            float speed = GameData.GetEffectiveSpeed(Definition);
            float x = transform.position.x + inputX * speed * dt;
            x = Mathf.Clamp(x, -16.5f, 16.5f);

            Fuel = Mathf.Max(0f, Fuel - Mathf.Abs(inputX) * 42f * dt);
            SnapToTerrain(x);
            RefreshAimVisuals();
            SoundManager.Instance?.SetEngineRunning(true);
        }

        public void StopEngineSound()
        {
            SoundManager.Instance?.SetEngineRunning(false);
        }

        public void AdjustAim(float deltaAngle, float deltaPower)
        {
            ElevationDeg = Mathf.Clamp(ElevationDeg + deltaAngle, -12f, 88f);
            Power = Mathf.Clamp(Power + deltaPower, 15f, 100f);
            RefreshAimVisuals();
        }

        public void SetAimDirect(float elevationDeg, float power)
        {
            ElevationDeg = Mathf.Clamp(elevationDeg, -12f, 88f);
            Power = Mathf.Clamp(power, 15f, 100f);
            RefreshAimVisuals();
        }

        public void SetFacing(int dir)
        {
            FacingDir = dir >= 0 ? 1 : -1;
            if (_visualRoot != null)
            {
                _visualRoot.localScale = new Vector3(_baseVisualScale.x * FacingDir, _baseVisualScale.y, 1f);
            }
            RefreshAimVisuals();
        }

        public void SetAimFromDragVector(Vector2 dragWorldDelta)
        {
            if (dragWorldDelta.sqrMagnitude < 0.04f) return;

            // Flip facing automatically if dragging behind tank
            if (dragWorldDelta.x > 0.25f) SetFacing(1);
            else if (dragWorldDelta.x < -0.25f) SetFacing(-1);

            float localX = Mathf.Abs(dragWorldDelta.x);
            float angle = Mathf.Atan2(dragWorldDelta.y, Mathf.Max(0.05f, localX)) * Mathf.Rad2Deg;
            ElevationDeg = Mathf.Clamp(angle, -12f, 88f);
            Power = Mathf.Clamp(dragWorldDelta.magnitude * 26f, 15f, 100f);
            RefreshAimVisuals();
        }

        public void SnapToTerrain(float x)
        {
            if (_terrain == null) return;
            float y = _terrain.GetHeightAt(x);
            Vector2 normal = _terrain.GetNormalAt(x);
            transform.position = new Vector3(x, y, 0f);
            float tilt = Mathf.Atan2(normal.y, normal.x) * Mathf.Rad2Deg - 90f;
            tilt = Mathf.Clamp(tilt, -38f, 38f);
            transform.rotation = Quaternion.Euler(0f, 0f, tilt);
        }

        public Vector2 GetLaunchVelocity(float angleOffsetDeg = 0f)
        {
            float bodyTilt = transform.eulerAngles.z;
            if (bodyTilt > 180f) bodyTilt -= 360f;

            float localAngle = ElevationDeg + angleOffsetDeg;
            float worldAngle = FacingDir > 0
                ? (localAngle + bodyTilt)
                : (180f - localAngle + bodyTilt);

            float rad = worldAngle * Mathf.Deg2Rad;
            float speed = Mathf.Lerp(6.0f, 22.5f, Power / 100f);
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * speed;
        }

        public Vector2 GetMuzzleWorldPosition()
        {
            return _muzzlePoint != null ? (Vector2)_muzzlePoint.position : HitCenter;
        }

        public int GetAmmo(int weaponIndex)
        {
            if (weaponIndex < 0 || weaponIndex >= _ammoCounts.Length) return 0;
            return _ammoCounts[weaponIndex];
        }

        public void CycleWeapon()
        {
            int count = GameData.Weapons.Count;
            for (int step = 1; step <= count; step++)
            {
                int candidate = (SelectedWeaponIndex + step) % count;
                if (_ammoCounts[candidate] != 0)
                {
                    SelectedWeaponIndex = candidate;
                    return;
                }
            }
            SelectedWeaponIndex = 0;
        }

        public bool ConsumeCurrentWeaponAmmo()
        {
            if (_ammoCounts[SelectedWeaponIndex] < 0) return true; // unlimited
            if (_ammoCounts[SelectedWeaponIndex] <= 0) return false;
            _ammoCounts[SelectedWeaponIndex]--;
            if (_ammoCounts[SelectedWeaponIndex] == 0)
            {
                // Auto-fallback after firing last special shell happens when next turn begins
            }
            return true;
        }

        public void EnsureValidWeaponSelected()
        {
            if (_ammoCounts[SelectedWeaponIndex] == 0) SelectedWeaponIndex = 0;
        }

        public void PlayFireRecoil()
        {
            StopCoroutine(nameof(RecoilRoutine));
            StartCoroutine(RecoilRoutine());
        }

        private IEnumerator RecoilRoutine()
        {
            Vector3 startPos = new Vector3(-0.10f, 1.05f, 0f);
            Vector3 kickPos = startPos + new Vector3(-0.26f, 0f, 0f);
            yield return Ease.Tween(0.06f, t =>
            {
                if (_turretPivot != null) _turretPivot.localPosition = Vector3.Lerp(startPos, kickPos, t);
            }, Ease.OutCubic, unscaled: false);
            yield return Ease.Tween(0.18f, t =>
            {
                if (_turretPivot != null) _turretPivot.localPosition = Vector3.Lerp(kickPos, startPos, t);
            }, Ease.OutBack, unscaled: false);
        }

        public void TakeDamage(int amount, bool directHit)
        {
            if (IsDead) return;
            CurrentHp = Mathf.Max(0, CurrentHp - amount);
            SoundManager.Instance?.PlayHit();

            string msg = directHit ? $"-{amount}!" : $"-{amount}";
            Color col = directHit ? TankPalette.DirectHitPopup : TankPalette.DamagePopup;
            VfxManager.Instance?.SpawnFloatingText(HitCenter, msg, col, directHit ? 7.2f : 6.0f);

            StartCoroutine(HitSquashFlash());
        }

        private IEnumerator HitSquashFlash()
        {
            if (_bodySr != null) _bodySr.color = TankPalette.DirectHitPopup;
            if (_turretSr != null) _turretSr.color = TankPalette.DirectHitPopup;
            yield return Ease.Tween(0.14f, t =>
            {
                if (_visualRoot == null) return;
                float s = Mathf.Lerp(0.86f, 1f, t);
                _visualRoot.localScale = new Vector3(_baseVisualScale.x * FacingDir * (2f - s), _baseVisualScale.y * s, 1f);
            }, Ease.OutBack, unscaled: false);

            Color baseCol = IsBoss ? TankPalette.BossTankTint : TankPalette.White;
            if (_bodySr != null) _bodySr.color = baseCol;
            if (_turretSr != null) _turretSr.color = baseCol;
        }

        private void RefreshAimVisuals()
        {
            UpdateTurretRotation();

            if (_powerText != null) _powerText.text = $"{Mathf.RoundToInt(Power)}\nPOWER";
            if (_angleText != null) _angleText.text = $"{Mathf.RoundToInt(ElevationDeg)}\nANGLE";

            if (_aimReadoutRoot != null)
            {
                // Keep readout upright regardless of terrain slope
                _aimReadoutRoot.transform.rotation = Quaternion.identity;
            }

            if (!_isTurnActive) return;

            Vector2 origin = GetMuzzleWorldPosition();
            Vector2 v0 = GetLaunchVelocity();
            for (int i = 0; i < _trajDots.Count; i++)
            {
                var dot = _trajDots[i];
                if (dot == null) continue;
                float t = (i + 1) * 0.085f;
                Vector2 p = origin + v0 * t + new Vector2(0f, 0.5f * Projectile.Gravity * t * t);
                dot.transform.position = new Vector3(p.x, p.y, -0.15f);
                dot.transform.rotation = Quaternion.identity;
                var c = TankPalette.TrajectoryDot;
                c.a = Mathf.Lerp(0.95f, 0.30f, i / 11f);
                dot.color = c;
            }
        }

        private void UpdateTurretRotation()
        {
            if (_turretPivot != null)
            {
                _turretPivot.localRotation = Quaternion.Euler(0f, 0f, ElevationDeg);
            }
        }
    }
}
