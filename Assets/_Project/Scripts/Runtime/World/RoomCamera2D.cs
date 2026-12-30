using UnityEngine;

namespace UnderTheRain.World
{
    /// <summary>
    /// Dual-mode camera follower (Orthographic 2D & Perspective 2.5D) that confines the visible viewport
    /// on the Z = 0 gameplay plane strictly within the active room's bounds.
    /// In 2.5D perspective mode (e.g. 24 deg vertical FOV at Z = -26.46 -> 20 x 11.25 units at Z = 0),
    /// depth parallax emerges organically from true 3D perspective while Z = 0 framing remains razor-accurate.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RoomCamera2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private RoomBounds initialRoom;
        [SerializeField] private float smoothTime = 0.08f;
        [Tooltip("Subtle vertical look-ahead offset so the floor doesn't dominate the lower half of the frame.")]
        [SerializeField] private float verticalFramingOffset = 0.65f;
        [Tooltip("Horizontal look-ahead distance in the player's movement direction.")]
        [SerializeField] private float horizontalLookAhead = 0.85f;
        [SerializeField] private float lookAheadSmoothTime = 0.22f;

        private Camera _camera;
        private RoomBounds _activeRoom;
        private Vector3 _velocity;
        private float _currentLookAheadX;
        private float _lookAheadVelocityX;
        private float _lastTargetX;
        private bool _hasLastTargetX;

        public RoomBounds ActiveRoom => _activeRoom;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (initialRoom != null)
            {
                SetRoom(initialRoom, snapImmediately: true);
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float dt = Time.deltaTime;
            float targetLookAhead = 0f;
            if (_hasLastTargetX && dt > 0.0001f)
            {
                float vx = (target.position.x - _lastTargetX) / dt;
                if (Mathf.Abs(vx) > 0.4f)
                {
                    targetLookAhead = Mathf.Sign(vx) * horizontalLookAhead;
                }
            }
            _lastTargetX = target.position.x;
            _hasLastTargetX = true;

            _currentLookAheadX = Mathf.SmoothDamp(_currentLookAheadX, targetLookAhead, ref _lookAheadVelocityX, lookAheadSmoothTime);

            Vector3 desired = new Vector3(
                target.position.x + _currentLookAheadX,
                target.position.y + (_camera != null && !_camera.orthographic ? verticalFramingOffset : 0f),
                transform.position.z);

            if (_activeRoom != null && _camera != null)
            {
                GetPlayPlaneHalfExtents(_camera, transform.position.z, out float halfWidth, out float halfHeight);
                Vector2 clamped = ClampCameraPosition(desired, _activeRoom.WorldBounds, halfWidth, halfHeight);
                desired.x = clamped.x;
                desired.y = clamped.y;
            }

            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            _hasLastTargetX = false;
        }

        public void SetRoom(RoomBounds room, bool snapImmediately = false)
        {
            _activeRoom = room;
            if (snapImmediately && target != null && _camera != null)
            {
                _currentLookAheadX = 0f;
                _lookAheadVelocityX = 0f;
                _lastTargetX = target.position.x;
                _hasLastTargetX = true;

                Vector3 pos = new Vector3(
                    target.position.x,
                    target.position.y + (!_camera.orthographic ? verticalFramingOffset : 0f),
                    transform.position.z);

                if (_activeRoom != null)
                {
                    GetPlayPlaneHalfExtents(_camera, transform.position.z, out float halfWidth, out float halfHeight);
                    Vector2 clamped = ClampCameraPosition(pos, _activeRoom.WorldBounds, halfWidth, halfHeight);
                    pos.x = clamped.x;
                    pos.y = clamped.y;
                }
                _velocity = Vector3.zero;
                transform.position = pos;
            }
        }

        /// <summary>
        /// Computes the visible half-width and half-height on the Z = 0 gameplay plane,
        /// supporting both Orthographic 2D cameras and Perspective 2.5D cameras.
        /// </summary>
        public static void GetPlayPlaneHalfExtents(Camera cam, float cameraZ, out float halfWidth, out float halfHeight)
        {
            if (cam.orthographic)
            {
                halfHeight = cam.orthographicSize;
                halfWidth = halfHeight * cam.aspect;
                return;
            }

            float distanceToPlayPlane = Mathf.Max(0.1f, Mathf.Abs(cameraZ));
            ComputePerspectiveHalfExtents(cam.fieldOfView, cam.aspect, distanceToPlayPlane, out halfWidth, out halfHeight);
        }

        /// <summary>
        /// Pure math helper for perspective frustum half-extents at a given distance to Z = 0.
        /// </summary>
        public static void ComputePerspectiveHalfExtents(float verticalFovDegrees, float aspect, float distanceToPlane, out float halfWidth, out float halfHeight)
        {
            float halfFovRad = verticalFovDegrees * 0.5f * Mathf.Deg2Rad;
            halfHeight = distanceToPlane * Mathf.Tan(halfFovRad);
            halfWidth = halfHeight * aspect;
        }

        /// <summary>
        /// Computes the camera Z coordinate (negative) required to frame a specific visible height on Z = 0
        /// for a given vertical FOV in degrees.
        /// </summary>
        public static float ComputeCameraDistanceForHeight(float verticalFovDegrees, float visiblePlayPlaneHeight)
        {
            float halfFovRad = Mathf.Max(1f, verticalFovDegrees * 0.5f) * Mathf.Deg2Rad;
            return (visiblePlayPlaneHeight * 0.5f) / Mathf.Tan(halfFovRad);
        }

        /// <summary>
        /// Clamps the camera center inside roomBounds; centers on any axis where the room is narrower than the viewport.
        /// </summary>
        public static Vector2 ClampCameraPosition(Vector2 desiredPosition, Bounds roomBounds, float halfWidth, float halfHeight)
        {
            float minX = roomBounds.min.x + halfWidth;
            float maxX = roomBounds.max.x - halfWidth;
            float x = minX > maxX ? roomBounds.center.x : Mathf.Clamp(desiredPosition.x, minX, maxX);

            float minY = roomBounds.min.y + halfHeight;
            float maxY = roomBounds.max.y - halfHeight;
            float y = minY > maxY ? roomBounds.center.y : Mathf.Clamp(desiredPosition.y, minY, maxY);

            return new Vector2(x, y);
        }
    }
}
