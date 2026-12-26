using UnityEngine;

namespace Silencio
{
    public interface IInteractable
    {
        string Prompt { get; }
        void Use();
    }

    public abstract class Device : MonoBehaviour, IInteractable
    {
        protected Operation game;
        protected Station info;
        protected SpriteRenderer icon;
        protected Attempt Run => game.Run;
        public Vector2 Position => transform.position;
        public abstract string Prompt { get; }
        public abstract void Use();
        public virtual void Refresh() { }

        public void Setup(Operation owner, Station data, SpriteRenderer image)
        {
            game = owner;
            info = data;
            icon = image;
            gameObject.AddComponent<CircleCollider2D>().isTrigger = true;
            GetComponent<CircleCollider2D>().radius = .1f;
            Refresh();
        }

        public static Device Install(GameObject obj, string type)
        {
            switch (type)
            {
                case "hide": return obj.AddComponent<Hideout>();
                case "radio": return obj.AddComponent<Radio>();
                case "exit": return obj.AddComponent<Door>();
                case "switch": return obj.AddComponent<SwitchPanel>();
                case "card":
                case "docs": return obj.AddComponent<Pickup>();
                default: throw new System.ArgumentException(type);
            }
        }
    }
}
