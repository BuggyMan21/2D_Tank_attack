using System;
using UnityEngine;

namespace TankOne
{
    /// <summary>
    /// Kinematic ballistic projectile supporting cluster splits, air strikes, crater carving, and splash damage.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        public const float Gravity = -12.0f;

        private Vector2 _velocity;
        private WeaponDefinition _weapon;
        private float _powerMultiplier;
        private TankController _owner;
        private DeformableTerrain _terrain;
        private TankController[] _targets;
        private Action<Projectile, Vector2, bool> _onImpact;

        private bool _hasSplit;
        private bool _isSubMunition;
        private float _age;
        private SpriteRenderer _sr;
        private TrailRenderer _trail;

        public bool IsAlive { get; private set; }

        public void Initialize(
            Vector2 startPos,
            Vector2 velocity,
            WeaponDefinition weapon,
            float powerMultiplier,
            TankController owner,
            DeformableTerrain terrain,
            TankController[] targets,
            Sprite sprite,
            bool isSubMunition,
            Action<Projectile, Vector2, bool> onImpact)
        {
            transform.position = new Vector3(startPos.x, startPos.y, -0.2f);
            _velocity = velocity;
            _weapon = weapon;
            _powerMultiplier = powerMultiplier;
            _owner = owner;
            _terrain = terrain;
            _targets = targets;
            _isSubMunition = isSubMunition;
            _onImpact = onImpact;
            _age = 0f;
            _hasSplit = false;
            IsAlive = true;

            EnsureVisuals(sprite);
            UpdateRotation();
        }

        private void EnsureVisuals(Sprite sprite)
        {
            if (_sr == null) _sr = gameObject.GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sprite;
            _sr.sortingLayerName = "Projectiles";
            _sr.sortingOrder = 15;
            _sr.color = _isSubMunition ? TankPalette.AccentCyan : TankPalette.White;
            transform.localScale = Vector3.one * (_isSubMunition ? 0.52f : 0.72f);

            if (_trail == null) _trail = gameObject.GetComponent<TrailRenderer>();
            if (_trail == null) _trail = gameObject.AddComponent<TrailRenderer>();
            _trail.time = 0.28f;
            _trail.startWidth = _isSubMunition ? 0.14f : 0.22f;
            _trail.endWidth = 0.02f;
            _trail.sortingLayerName = "Projectiles";
            _trail.sortingOrder = 14;
            var mat = new Material(Shader.Find("Sprites/Default"));
            _trail.sharedMaterial = mat;
            _trail.startColor = _isSubMunition ? TankPalette.AccentCyan : TankPalette.TrajectoryDot;
            _trail.endColor = TankPalette.Clear;
            _trail.Clear();
        }

        private void Update()
        {
            if (!IsAlive) return;

            float dt = Time.deltaTime;
            _age += dt;
            _velocity.y += Gravity * dt;

            Vector2 pos = transform.position;
            Vector2 nextPos = pos + _velocity * dt;

            // Cluster splits right past apex
            if (_weapon.IsCluster && !_isSubMunition && !_hasSplit && _age > 0.22f && _velocity.y < -0.5f)
            {
                _hasSplit = true;
                Detonate(pos, directHit: false, spawnSubClusters: true);
                return;
            }

            // Check direct tank hit (ignore owner for first 0.18s)
            if (_targets != null)
            {
                foreach (var t in _targets)
                {
                    if (t == null || t.IsDead) continue;
                    if (t == _owner && _age < 0.18f) continue;

                    Vector2 tankCenter = t.HitCenter;
                    if (Vector2.Distance(nextPos, tankCenter) <= 0.88f)
                    {
                        Detonate(nextPos, directHit: true, spawnSubClusters: false);
                        return;
                    }
                }
            }

            // Check terrain collision
            if (_terrain != null)
            {
                float groundY = _terrain.GetHeightAt(nextPos.x);
                if (nextPos.y <= groundY)
                {
                    Detonate(new Vector2(nextPos.x, groundY), directHit: false, spawnSubClusters: false);
                    return;
                }
            }

            // Out of bounds safety
            if (nextPos.x < -30f || nextPos.x > 30f || nextPos.y < -15f)
            {
                IsAlive = false;
                _onImpact?.Invoke(this, nextPos, false);
                Destroy(gameObject);
                return;
            }

            transform.position = new Vector3(nextPos.x, nextPos.y, -0.2f);
            UpdateRotation();
        }

        private void UpdateRotation()
        {
            if (_velocity.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(_velocity.y, _velocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void Detonate(Vector2 impactPos, bool directHit, bool spawnSubClusters)
        {
            IsAlive = false;

            if (spawnSubClusters)
            {
                VfxManager.Instance?.SpawnExplosion(impactPos, 0.9f);
                SoundManager.Instance?.PlayFire(1.35f);
                _onImpact?.Invoke(this, impactPos, true);
                Destroy(gameObject);
                return;
            }

            float radius = _weapon.BlastRadius * (_isSubMunition ? 0.8f : 1f);
            float depth = _weapon.CraterDepth * (_isSubMunition ? 0.65f : 1f);

            _terrain?.CarveCrater(impactPos.x, radius, depth);
            VfxManager.Instance?.SpawnExplosion(impactPos, radius);
            SoundManager.Instance?.PlayExplosion(radius);

            // Splash damage to any tanks in blast radius
            if (_targets != null)
            {
                foreach (var t in _targets)
                {
                    if (t == null || t.IsDead) continue;
                    float dist = Vector2.Distance(impactPos, t.HitCenter);
                    float maxDist = radius + 0.85f;
                    if (dist <= maxDist)
                    {
                        float falloff = directHit && dist < 0.95f
                            ? 1f
                            : Mathf.Clamp01(1f - (dist / maxDist) * 0.72f);

                        int dmg = Mathf.RoundToInt(_weapon.BaseDamage * _powerMultiplier * falloff);
                        if (_isSubMunition) dmg = Mathf.RoundToInt(dmg * 0.68f);
                        dmg = Mathf.Max(15, dmg);

                        t.TakeDamage(dmg, directHit && dist < 0.95f);
                    }
                }
            }

            _onImpact?.Invoke(this, impactPos, false);
            Destroy(gameObject);
        }
    }
}
