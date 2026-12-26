using System;
using UnityEngine;

namespace Silencio
{
    [Serializable]
    public sealed class Mission
    {
        public string title, objective, hint, requiredItem;
        public int width, height, limit;
        public Vector2 spawn;
        public Block[] blocks;
        public Station[] stations;
        public Patrol[] patrols;
    }

    [Serializable]
    public sealed class Block
    {
        public Vector2 center, size;
        public string type;
    }

    [Serializable]
    public sealed class Station
    {
        public string type;
        public Vector2 position;
        public int guard;
        public Vector2[] route;
    }

    [Serializable]
    public sealed class Patrol
    {
        public Vector2[] points;
        public bool camera;
        public float heading, sweep, speed, range, angle;
    }

    public static class Layers
    {
        public const int Solid = 8, Player = 9, Guard = 10, Device = 11;
        public static readonly LayerMask Walls = 1 << Solid;
        public static readonly LayerMask Usable = 1 << Device;
    }
}
