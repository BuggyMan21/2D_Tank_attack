using System.Collections;
using UnityEngine;

namespace TankOne
{
    /// <summary>
    /// Tactical artillery AI that repositions slightly, solves a ballistic firing arc toward the player
    /// with realistic variance, chooses an appropriate weapon, and fires.
    /// </summary>
    public class AIController : MonoBehaviour
    {
        private bool _bossRageTriggered;

        public void ResetForMatch() => _bossRageTriggered = false;

        public IEnumerator ExecuteTurn(
            TankController aiTank,
            TankController playerTank,
            DeformableTerrain terrain,
            float aimJitterDeg,
            bool isBoss,
            System.Action fireCallback)
        {
            yield return new WaitForSeconds(0.55f);
            if (aiTank == null || playerTank == null || aiTank.IsDead) yield break;

            // Boss rage phase below 50% HP: refills special weapons and announces rage!
            if (isBoss && !_bossRageTriggered && aiTank.IsEnragedBoss)
            {
                _bossRageTriggered = true;
                aiTank.RefillSpecialAmmo();
                VfxManager.Instance?.SpawnFloatingText(aiTank.HitCenter, "BOSS RAGE!", TankPalette.BossCrimson, 7.5f);
                SoundManager.Instance?.PlayUpgrade();
            }

            // Face player
            int dirToPlayer = playerTank.transform.position.x >= aiTank.transform.position.x ? 1 : -1;
            aiTank.SetFacing(dirToPlayer);

            // Small tactical movement
            float moveDir = Random.value > 0.5f ? 1f : -1f;
            float moveTime = Random.Range(0.25f, 0.65f);
            float elapsed = 0f;
            while (elapsed < moveTime && aiTank.Fuel > 20f)
            {
                aiTank.MoveHorizontal(moveDir, Time.deltaTime);
                elapsed += Time.deltaTime;
                yield return null;
            }
            aiTank.StopEngineSound();

            // Re-face player after move
            dirToPlayer = playerTank.transform.position.x >= aiTank.transform.position.x ? 1 : -1;
            aiTank.SetFacing(dirToPlayer);

            // Bosses pick special weapons more frequently
            float specialChance = isBoss ? 0.78f : 0.45f;
            if (Random.value < specialChance)
            {
                for (int i = 0; i < Random.Range(1, 5); i++) aiTank.CycleWeapon();
            }

            // Solve best angle/power numerically by simulating trajectory arcs
            SolveBallisticArc(aiTank, playerTank.HitCenter, terrain, out float bestAngle, out float bestPower);

            // Level-scaled aim variance
            float powerJitter = aimJitterDeg * 1.3f;
            bestAngle = Mathf.Clamp(bestAngle + Random.Range(-aimJitterDeg, aimJitterDeg), 10f, 80f);
            bestPower = Mathf.Clamp(bestPower + Random.Range(-powerJitter, powerJitter), 25f, 100f);

            // Smoothly animate AI adjusting aim
            float startAng = aiTank.ElevationDeg;
            float startPow = aiTank.Power;
            yield return Ease.Tween(0.65f, t =>
            {
                aiTank.SetAimDirect(Mathf.Lerp(startAng, bestAngle, t), Mathf.Lerp(startPow, bestPower, t));
            }, Ease.OutCubic, unscaled: false);

            yield return new WaitForSeconds(0.25f);
            fireCallback?.Invoke();
        }

        private static void SolveBallisticArc(TankController ai, Vector2 target, DeformableTerrain terrain, out float bestAngle, out float bestPower)
        {
            bestAngle = 42f;
            bestPower = 72f;
            float bestDist = float.MaxValue;

            Vector2 origin = ai.HitCenter + new Vector2(ai.FacingDir * 0.6f, 0.45f);
            float bodyTilt = ai.transform.eulerAngles.z;
            if (bodyTilt > 180f) bodyTilt -= 360f;

            for (float ang = 18f; ang <= 74f; ang += 6f)
            {
                float worldAngle = ai.FacingDir > 0 ? (ang + bodyTilt) : (180f - ang + bodyTilt);
                float rad = worldAngle * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                for (float pow = 30f; pow <= 100f; pow += 5f)
                {
                    float speed = Mathf.Lerp(6.0f, 22.5f, pow / 100f);
                    Vector2 vel = dir * speed;
                    Vector2 p = origin;
                    const float dt = 0.06f;

                    for (int step = 0; step < 65; step++)
                    {
                        vel.y += Projectile.Gravity * dt;
                        p += vel * dt;

                        float d = Vector2.Distance(p, target);
                        if (d < bestDist)
                        {
                            bestDist = d;
                            bestAngle = ang;
                            bestPower = pow;
                        }

                        if (terrain != null && p.y <= terrain.GetHeightAt(p.x)) break;
                    }
                }
            }
        }
    }
}
