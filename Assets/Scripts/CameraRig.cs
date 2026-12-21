using UnityEngine;

namespace Frenix
{
    public class CameraRig : MonoBehaviour
    {
        public Transform target;
        public int mode;
        public static readonly string[] ModeNames = { "Kamera belakang", "Kamera dekat", "Kamera samping" };

        Camera cam;
        float yaw;
        Vector3 smoothPos;
        bool init;

        static readonly Vector3[] Offsets =
        {
            new Vector3(0f, 3.4f, -10.5f),
            new Vector3(0f, 1.9f, -6.3f),
            new Vector3(8.5f, 2.6f, -1.5f),
        };

        void Awake() { cam = GetComponent<Camera>(); }

        public void NextMode() { mode = (mode + 1) % Offsets.Length; }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            float targetYaw = target.eulerAngles.y;
            if (!init) { yaw = targetYaw; init = true; }
            yaw = Mathf.LerpAngle(yaw, targetYaw, 1f - Mathf.Exp(-2.6f * dt));
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);

            Vector3 desired = target.position + q * Offsets[mode];
            float floor = Mathf.Max(WaterWaves.Height(desired.x, desired.z) + 0.7f, WorldGen.Height(desired.x, desired.z) + 1.2f);
            desired.y = Mathf.Max(desired.y, floor);

            smoothPos = Vector3.Lerp(smoothPos == Vector3.zero ? desired : smoothPos, desired, 1f - Mathf.Exp(-9f * dt));
            transform.position = smoothPos;

            Vector3 look = target.position + Vector3.up * 1.1f + q * Vector3.forward * (mode == 0 ? 4.5f : 1.5f);
            Quaternion want = Quaternion.LookRotation(look - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-12f * dt));

            var boat = target.GetComponent<BoatController>();
            float speed = boat != null ? boat.SpeedMS : 0f;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 58f + Mathf.Clamp01(speed / 18f) * 9f, 1f - Mathf.Exp(-3f * dt));
        }

        public void Snap() { init = false; smoothPos = Vector3.zero; }
    }
}
