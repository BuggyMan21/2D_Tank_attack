using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace TankOne
{
    /// <summary>
    /// Pooled 2D ParticleSystem bursts (explosions, muzzle flash, confetti) and floating damage/reward popups.
    /// </summary>
    public class VfxManager : MonoBehaviour
    {
        public static VfxManager Instance { get; private set; }

        [SerializeField] private Sprite softCircleSprite;
        [SerializeField] private Sprite solidCircleSprite;

        private ObjectPool<ParticleSystem> _explosionPool;
        private ObjectPool<ParticleSystem> _muzzlePool;
        private ParticleSystem _confettiSystem;
        private Material _particleMat;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _particleMat = new Material(Shader.Find("Sprites/Default"));

            _explosionPool = new ObjectPool<ParticleSystem>(
                createFunc: CreateExplosionSystem,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps => { ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.gameObject.SetActive(false); },
                collectionCheck: false,
                defaultCapacity: 6,
                maxSize: 20
            );

            _muzzlePool = new ObjectPool<ParticleSystem>(
                createFunc: CreateMuzzleSystem,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps => { ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.gameObject.SetActive(false); },
                collectionCheck: false,
                defaultCapacity: 4,
                maxSize: 12
            );

            _confettiSystem = CreateConfettiSystem();
        }

        public void SetSprites(Sprite soft, Sprite solid)
        {
            softCircleSprite = soft;
            solidCircleSprite = solid;
        }

        public void SpawnExplosion(Vector3 pos, float radius = 1.4f)
        {
            var ps = _explosionPool.Get();
            ps.transform.position = pos;
            ps.transform.localScale = Vector3.one * Mathf.Clamp(radius / 1.35f, 0.7f, 1.8f);
            ps.Play();
            StartCoroutine(ReleaseAfter(ps, _explosionPool, 1.0f));
        }

        public void SpawnMuzzleFlash(Vector3 pos, float angleDeg)
        {
            var ps = _muzzlePool.Get();
            ps.transform.position = pos;
            ps.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            ps.Play();
            StartCoroutine(ReleaseAfter(ps, _muzzlePool, 0.45f));
        }

        public void SpawnVictoryConfetti(Vector3 pos)
        {
            if (_confettiSystem == null) return;
            _confettiSystem.transform.position = pos;
            _confettiSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _confettiSystem.Play();
        }

        public void SpawnFloatingText(Vector3 worldPos, string text, Color color, float fontSize = 6.5f)
        {
            var go = new GameObject("FloatingText");
            go.transform.position = worldPos + new Vector3(0f, 1.1f, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = TankPalette.TextShadow;

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sortingLayerName = "VFX";
                renderer.sortingOrder = 40;
            }
            StartCoroutine(AnimateFloatingText(go, tmp));
        }

        private IEnumerator AnimateFloatingText(GameObject go, TextMeshPro tmp)
        {
            Vector3 start = go.transform.position;
            Vector3 end = start + new Vector3(0f, 1.4f, 0f);
            Color baseCol = tmp.color;

            // Pop in
            yield return Ease.Tween(0.18f, t =>
            {
                if (go == null) return;
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.15f, t);
            }, Ease.OutBack);

            // Drift up and fade
            yield return Ease.Tween(0.65f, t =>
            {
                if (go == null) return;
                go.transform.position = Vector3.Lerp(start, end, t);
                go.transform.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.9f, t);
                var c = baseCol;
                c.a = 1f - t * t;
                tmp.color = c;
            }, Ease.OutCubic);

            if (go != null) Destroy(go);
        }

        private IEnumerator ReleaseAfter(ParticleSystem ps, ObjectPool<ParticleSystem> pool, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (ps != null && ps.gameObject.activeSelf) pool.Release(ps);
        }

        private ParticleSystem CreateExplosionSystem()
        {
            var go = new GameObject("ExplosionVFX");
            go.transform.SetParent(transform);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 1.05f);
            main.gravityModifier = 0.6f;

            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(TankPalette.ExplosionCore, 0f),
                    new GradientColorKey(TankPalette.ExplosionMid, 0.45f),
                    new GradientColorKey(TankPalette.ExplosionSmoke, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.85f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = grad;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            SetupParticleRenderer(go, softCircleSprite, 25);
            go.SetActive(false);
            return ps;
        }

        private ParticleSystem CreateMuzzleSystem()
        {
            var go = new GameObject("MuzzleVFX");
            go.transform.SetParent(transform);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.55f);
            main.startColor = TankPalette.MuzzleFlash;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.08f;

            SetupParticleRenderer(go, softCircleSprite, 22);
            go.SetActive(false);
            return ps;
        }

        private ParticleSystem CreateConfettiSystem()
        {
            var go = new GameObject("ConfettiVFX");
            go.transform.SetParent(transform);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.4f;
            main.startLifetime = 1.2f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.32f);
            main.gravityModifier = 1.2f;
            main.useUnscaledTime = true;
            main.startColor = new ParticleSystem.MinMaxGradient(TankPalette.AccentGold, TankPalette.AccentCyan);

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 45f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            SetupParticleRenderer(go, solidCircleSprite, 35);
            return ps;
        }

        private void SetupParticleRenderer(GameObject go, Sprite sprite, int order)
        {
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = _particleMat;
            pr.sortingLayerName = "VFX";
            pr.sortingOrder = order;
            if (sprite != null)
            {
                var texSheet = go.GetComponent<ParticleSystem>().textureSheetAnimation;
                texSheet.enabled = true;
                texSheet.mode = ParticleSystemAnimationMode.Sprites;
                texSheet.AddSprite(sprite);
            }
        }
    }
}
