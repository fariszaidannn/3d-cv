using UnityEngine;
using UnityEngine.InputSystem;

namespace FarisCV3D
{
    /// <summary>Third-person orbit camera: right-drag to orbit, mouse wheel to zoom.</summary>
    public class CVCameraFollow : MonoBehaviour
    {
        public Transform target;
        public float distance = 13f;
        public float minDistance = 6f;
        public float maxDistance = 24f;
        public float pitch = 30f;
        public float yaw = 20f;
        public float focusHeight = 1.3f;
        public float followSharpness = 6f;
        [HideInInspector] public bool inputEnabled = true;

        Vector3 m_Focus;
        float m_Distance;

        void Start()
        {
            m_Focus = target ? target.position + Vector3.up * focusHeight : Vector3.zero;
            m_Distance = distance;
        }

        void LateUpdate()
        {
            var mouse = Mouse.current;
            if (inputEnabled && mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    yaw += d.x * 0.2f;
                    pitch = Mathf.Clamp(pitch - d.y * 0.15f, 10f, 70f);
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * 1.2f, minDistance, maxDistance);
            }

            float k = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            if (target) m_Focus = Vector3.Lerp(m_Focus, target.position + Vector3.up * focusHeight, k);
            m_Distance = Mathf.Lerp(m_Distance, distance, k);

            var rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(m_Focus - rot * Vector3.forward * m_Distance, rot);
        }
    }
}
