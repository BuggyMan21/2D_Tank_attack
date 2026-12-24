using Unity.Cinemachine;
using UnityEngine;

namespace TankOne
{
    /// <summary>
    /// Cinemachine 3.x 2D camera rig with smooth follow target switching, overview framing, and explosion impulse shake.
    /// </summary>
    public class CameraRigController : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera cinemachineCam;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private Transform camTargetProxy;

        private Transform _followTarget;
        private Vector3 _targetPos;
        private bool _overviewMode;

        public void Initialize(CinemachineCamera cam, CinemachineImpulseSource impulse, Transform proxy)
        {
            cinemachineCam = cam;
            impulseSource = impulse;
            camTargetProxy = proxy;

            if (cinemachineCam != null && camTargetProxy != null)
            {
                cinemachineCam.Follow = camTargetProxy;
            }
        }

        public void SetHangarMode()
        {
            _followTarget = null;
            _overviewMode = false;
            _targetPos = new Vector3(0f, 0f, 0f);
            if (camTargetProxy != null) camTargetProxy.position = _targetPos;
            if (cinemachineCam != null) cinemachineCam.Lens.OrthographicSize = 7.5f;
        }

        public void SetBattleOverview()
        {
            _followTarget = null;
            _overviewMode = true;
            _targetPos = new Vector3(0f, -0.5f, 0f);
            if (cinemachineCam != null) cinemachineCam.Lens.OrthographicSize = 7.5f;
        }

        public void FollowTransform(Transform target, float orthoSize = 7.0f)
        {
            _overviewMode = false;
            _followTarget = target;
            if (cinemachineCam != null) cinemachineCam.Lens.OrthographicSize = orthoSize;
        }

        public void TriggerExplosionShake(float force = 0.6f)
        {
            if (!GameData.ScreenShakeEnabled || impulseSource == null) return;
            impulseSource.GenerateImpulseWithForce(force);
        }

        private void LateUpdate()
        {
            if (camTargetProxy == null) return;

            if (_followTarget != null)
            {
                // Clamp horizontally so camera keeps sky/terrain framed cleanly
                float clampedX = Mathf.Clamp(_followTarget.position.x, -5.2f, 5.2f);
                float clampedY = Mathf.Clamp(_followTarget.position.y + 0.8f, -1.2f, 3.2f);
                _targetPos = new Vector3(clampedX, clampedY, 0f);
            }
            else if (_overviewMode)
            {
                _targetPos = new Vector3(0f, -0.4f, 0f);
            }

            camTargetProxy.position = Vector3.Lerp(camTargetProxy.position, _targetPos, Time.unscaledDeltaTime * 5.5f);
        }
    }
}
