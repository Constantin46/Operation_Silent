using UnityEngine;
using UnityEngine.InputSystem;

namespace Silencio
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] float speed = 3;
        Rigidbody2D body;
        Vector2 direction;
        SpriteRenderer avatar;
        public Vector2 Position => body.position;

        public void Setup(SpriteRenderer image)
        {
            avatar = image;
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            GetComponent<CircleCollider2D>().radius = 0.32f;
        }

        public void ReadInput(Keyboard keys)
        {
            if (keys == null) { Stop(); return; }
            int x = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0)
                - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0);
            int y = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1 : 0)
                - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1 : 0);
            direction = new Vector2(x, y).normalized;
            if (direction.sqrMagnitude > 0) avatar.transform.up = direction;
        }

        public void Stop()
        {
            direction = Vector2.zero;
            body.linearVelocity = Vector2.zero;
        }

        public void Conceal(bool hidden)
        {
            Stop();
            avatar.enabled = !hidden;
        }

        void FixedUpdate() => body.linearVelocity = direction * speed;
    }
}
