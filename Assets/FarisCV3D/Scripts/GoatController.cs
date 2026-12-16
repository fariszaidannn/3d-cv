using System;
using UnityEngine;

namespace FarisCV3D
{
    /// <summary>
    /// Moves the golden animal. Two ways to drive it: point-and-click (GoTo) and
    /// direct keyboard input (SetManualInput). Drives the ithappy animator's
    /// "Vert" (moving) and "State" (walk to run) parameters.
    /// </summary>
    public class GoatController : MonoBehaviour
    {
        public float walkSpeed = 3.2f;
        public float runSpeed = 7f;
        public float acceleration = 14f;
        public float turnSpeed = 600f;
        [Tooltip("Body radius used to keep the goat out of trees and rocks.")]
        public float bodyRadius = 0.6f;
        [Tooltip("The goat stays inside this distance from the world centre.")]
        public float worldRadius = 25f;

        public event Action<CVStation> ArrivedAtStation;

        public bool IsMoving => m_Speed > 0.1f;
        public CVStation TargetStation => m_TargetStation;

        Animator m_Animator;
        Vector3? m_Destination;
        CVStation m_TargetStation;
        Vector2 m_ManualInput;
        bool m_ManualRun;
        float m_Speed, m_AnimMove, m_AnimRun;
        Vector3? m_FaceTowards;
        static readonly int k_Vert = Animator.StringToHash("Vert");
        static readonly int k_State = Animator.StringToHash("State");

        void Awake()
        {
            m_Animator = GetComponentInChildren<Animator>();
            if (m_Animator) m_Animator.applyRootMotion = false;
        }

        public void GoTo(Vector3 point, CVStation station = null)
        {
            point.y = transform.position.y;
            m_Destination = point;
            m_TargetStation = station;
            m_FaceTowards = null;
        }

        public void Stop()
        {
            m_Destination = null;
            m_TargetStation = null;
        }

        /// <summary>Camera-relative stick input, x = right, y = forward.</summary>
        public void SetManualInput(Vector2 input, bool run)
        {
            m_ManualInput = Vector2.ClampMagnitude(input, 1f);
            m_ManualRun = run;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            Vector3 dir = Vector3.zero;
            float targetSpeed = 0f;

            if (m_ManualInput.sqrMagnitude > 0.01f)
            {
                // Keyboard steering cancels any click destination.
                m_Destination = null;
                m_TargetStation = null;
                m_FaceTowards = null;
                var cam = Camera.main ? Camera.main.transform : transform;
                Vector3 fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                dir = (fwd * m_ManualInput.y + right * m_ManualInput.x).normalized;
                targetSpeed = (m_ManualRun ? runSpeed : walkSpeed) * m_ManualInput.magnitude;
            }
            else if (m_Destination.HasValue)
            {
                Vector3 to = m_Destination.Value - pos;
                to.y = 0;
                float dist = to.magnitude;
                if (dist < 0.2f)
                {
                    var arrived = m_TargetStation;
                    m_Destination = null;
                    m_TargetStation = null;
                    if (arrived)
                    {
                        m_FaceTowards = arrived.Position;
                        ArrivedAtStation?.Invoke(arrived);
                    }
                }
                else
                {
                    dir = to / dist;
                    // Long trips are run, short ones walked, and we slow down at the end.
                    targetSpeed = dist > 7f ? runSpeed : walkSpeed;
                    targetSpeed = Mathf.Min(targetSpeed, Mathf.Max(1.2f, dist * 2.2f));
                }
            }

            // Turn.
            Vector3 face = dir;
            if (face.sqrMagnitude < 0.01f && m_FaceTowards.HasValue)
            {
                face = m_FaceTowards.Value - pos;
                face.y = 0;
                if (Vector3.Angle(transform.forward, face) < 2f) m_FaceTowards = null;
            }
            if (face.sqrMagnitude > 0.0001f)
            {
                var want = Quaternion.LookRotation(face.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * dt);
            }

            // Slow down while turning sharply so it does not slide sideways.
            if (dir.sqrMagnitude > 0.01f)
                targetSpeed *= Mathf.Clamp01(Vector3.Dot(transform.forward, dir) * 1.4f);

            m_Speed = Mathf.MoveTowards(m_Speed, targetSpeed, acceleration * dt);
            pos += transform.forward * (m_Speed * dt);

            // Keep out of trees and rocks.
            foreach (var s in CVStation.All)
            {
                Vector3 d = pos - s.Position;
                d.y = 0;
                float min = s.blockRadius + bodyRadius;
                if (d.sqrMagnitude < min * min && d.sqrMagnitude > 0.0001f)
                    pos = s.Position + d.normalized * min + Vector3.up * (pos.y - s.Position.y);
            }

            // Stay on the island.
            Vector3 flat = new Vector3(pos.x, 0, pos.z);
            if (flat.magnitude > worldRadius)
            {
                flat = flat.normalized * worldRadius;
                pos = new Vector3(flat.x, pos.y, flat.z);
            }
            transform.position = pos;

            // Animation.
            if (m_Animator)
            {
                float move = m_Speed > 0.15f ? 1f : 0f;
                float run = Mathf.Clamp01((m_Speed - walkSpeed) / Mathf.Max(0.01f, runSpeed - walkSpeed));
                m_AnimMove = Mathf.MoveTowards(m_AnimMove, move, dt * 5f);
                m_AnimRun = Mathf.MoveTowards(m_AnimRun, run, dt * 3f);
                m_Animator.SetFloat(k_Vert, m_AnimMove);
                m_Animator.SetFloat(k_State, m_AnimRun);
            }
        }
    }
}
