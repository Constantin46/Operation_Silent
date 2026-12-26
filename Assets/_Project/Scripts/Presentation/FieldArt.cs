using System.Collections.Generic;
using UnityEngine;

namespace Silencio
{
    // Gráficos provisionales. Un sprite importado del mismo nombre en Resources/Arte
    // sustituye cada icono; el mapa no depende de la resolución de esas imágenes.
    public sealed class FieldArt
    {
        readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        readonly List<Object> owned = new List<Object>();
        public readonly Material Ink;
        static readonly Color32 Deep = Hex(0x091520), Steel = Hex(0x587383), Ice = Hex(0xd1e8e7);
        static readonly Color32 Gold = Hex(0xffcf57), Mint = Hex(0x51f3d0), Coral = Hex(0xff8050);
        static readonly Color32 Violet = Hex(0xd4a0ff), Blue = Hex(0x71bcff);

        public static Color32 Hex(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        public FieldArt(Shader shader) { Ink = new Material(shader); owned.Add(Ink); }

        public void Release()
        {
            foreach (Object asset in owned) Object.Destroy(asset);
        }

        public SpriteRenderer Place(Transform parent, Sprite sprite, Vector2 size, int order)
        {
            var go = new GameObject(sprite.name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
            var view = go.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sharedMaterial = Ink;
            view.sortingOrder = order;
            return view;
        }

        public Sprite Icon(string key)
        {
            if (icons.TryGetValue(key, out var saved)) return saved;
            Sprite replacement = Resources.Load<Sprite>("Arte/" + key);
            if (replacement != null) return icons[key] = replacement;
            var p = new CanvasPixels(24, 24);
            if (key == "player" || key == "guard")
            {
                Color32 suit = key == "player" ? Mint : Coral;
                p.Circle(12, 11, 11, Deep);
                p.Rect(2, 6, 20, 9, suit);
                p.Rect(4, 5, 16, 5, Steel);
                p.Circle(12, 11, 8, Deep);
                p.Circle(12, 12, 6, suit);
                p.Rect(8, 12, 9, 3, Deep);
                p.Rect(10, 13, 6, 1, Ice);
                for (int i = 0; i < 4; i++) p.Rect(9+i, 20+i, 7-i*2, 1, suit);
            }
            else
            {
                Color32 border = key == "card" || key == "docs" ? Gold :
                    key == "exit" || key == "open" ? Mint :
                    key == "hide" ? Blue : key == "off" ? Steel : Violet;
                p.Rect(0, 0, 24, 24, Deep);
                p.Rect(1, 1, 22, 22, border);
                p.Rect(2, 2, 20, 20, Deep);
                switch (key)
                {
                    case "card":
                        p.Rect(4, 7, 16, 11, Gold); p.Rect(4, 13, 16, 2, Deep);
                        p.Rect(6, 9, 5, 2, Deep); break;
                    case "docs":
                        p.Rect(5, 4, 12, 14, Steel); p.Rect(8, 7, 11, 13, Gold);
                        for (int y=11; y<19; y+=3) p.Rect(10, y, 7, 1, Deep);
                        break;
                    case "radio":
                        p.Rect(5, 5, 12, 12, Violet); p.Rect(6, 16, 2, 5, Violet);
                        p.Circle(11, 10, 4, Deep); p.Circle(11, 10, 2, Violet);
                        p.Rect(8, 15, 6, 1, Deep); p.Rect(18, 13, 1, 5, Ice);
                        p.Rect(20, 11, 1, 8, Ice); break;
                    case "hide":
                        p.Rect(5, 4, 14, 16, Blue); p.Rect(7, 4, 10, 14, Deep);
                        for (int y=11; y<=16; y+=2) p.Rect(9, y, 6, 1, Blue);
                        p.Rect(13, 7, 2, 2, Ice); break;
                    case "camera":
                        p.Rect(4, 4, 16, 10, Violet); p.Circle(12, 10, 5, Deep);
                        p.Circle(12, 10, 3, Ice); p.Rect(9, 15, 6, 4, Violet); break;
                    case "switch":
                    case "off":
                        p.Rect(4, 7, 16, 10, border); p.Rect(6, 9, 12, 6, Deep);
                        p.Rect(key == "off" ? 6 : 12, 9, 6, 6, border); break;
                    default:
                        p.Rect(5, 11, 13, 3, Mint);
                        for (int i=0;i<6;i++) p.Rect(12+i, 6+i, 2, 13-2*i, Mint);
                        if (key == "exit") p.Rect(19, 5, 2, 14, Gold);
                        break;
                }
            }
            return icons[key] = Finish(p, key);
        }

        public Sprite Floor(int number, int width, int height)
        {
            var p = new CanvasPixels(width*16, height*16);
            Color32 fill = Hex(number == 1 ? 0x193039 : number == 2 ? 0x242f3c : 0x222942);
            Color32 line = Hex(number == 1 ? 0x203b43 : number == 2 ? 0x2d3b49 : 0x303957);
            p.Rect(0, 0, p.W, p.H, fill);
            for (int x=0; x<p.W; x+=32)
            {
                p.Rect(x, 0, 1, p.H, line);
                for (int y=0; y<p.H; y+=32)
                {
                    p.Rect(x, y, 32, 1, line);
                    p.Rect(x+2, y+2, 1, 1, Steel);
                    if ((x/32 + y/32*3)%11 == 0)
                        for (int i=0; i<5; i++) p.Rect(x+10, y+10+i*2, 12, 1, Deep);
                }
            }
            for (int x=0; x<p.W; x+=12)
            {
                p.Rect(x, 4, 8, 1, Steel); p.Rect(x, p.H-5, 8, 1, Steel);
            }
            return Finish(p, "Suelo");
        }

        public Sprite Block(Block block)
        {
            int w = Mathf.RoundToInt(block.size.x * 16), h = Mathf.RoundToInt(block.size.y * 16);
            string id = block.type + w + ":" + h;
            if (icons.TryGetValue(id, out var s)) return s;
            var p = new CanvasPixels(w,h);
            var face = Hex(block.type == "crate" ? 0x72604a : block.type == "rack" ? 0x3c505e : 0x415767);
            p.Rect(0, 0, w, h, Deep);
            p.Rect(1, 4, w-2, h-5, face);
            p.Rect(1, h-2, w-2, 1, Steel);
            if (block.type == "gate")
            {
                for (int y=0;y<h;y+=6) p.Rect(2,y,w-4,2,Violet);
            }
            else if (block.type == "rack")
            {
                for (int y=6;y<h-2;y+=10)
                for (int x=4;x<w-3;x+=13)
                {
                    p.Rect(x,y,11,8,Deep); p.Rect(x+1,y+1,9,5,Steel);
                    p.Rect(x+2,y+4,3,1,Gold);
                }
            }
            else
            {
                for (int x=2;x<w-2;x+=24)
                for (int y=5;y<h-2;y+=24)
                {
                    int dx=Mathf.Min(22,w-x-2), dy=Mathf.Min(22,h-y-2);
                    p.Rect(x,y,dx,1,Deep); p.Rect(x,y,1,dy,Deep);
                    p.Rect(x+2,y+2,2,2,Steel);
                    if (block.type == "crate")
                        for(int i=1;i<Mathf.Min(dx,dy);i++)
                        {
                            p.Rect(x+i,y+i,2,1,Deep); p.Rect(x+dx-i,y+i,2,1,Deep);
                        }
                }
            }
            return icons[id] = Finish(p, id);
        }

        Sprite Finish(CanvasPixels p, string name)
        {
            var tex = new Texture2D(p.W, p.H, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(p.Pixels);
            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(tex, new Rect(0,0,p.W,p.H), Vector2.one*.5f, 16, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            owned.Add(sprite); owned.Add(tex);
            return sprite;
        }

        sealed class CanvasPixels
        {
            public readonly int W, H;
            public readonly Color32[] Pixels;
            public CanvasPixels(int w, int h) { W=w; H=h; Pixels = new Color32[w*h]; }
            public void Rect(int x,int y,int width,int height,Color32 color)
            {
                for(int j=y;j<y+height && j<H;j++)
                for(int i=x;i<x+width && i<W;i++) Pixels[j*W+i]=color;
            }
            public void Circle(int x,int y,int radius,Color32 color)
            {
                for(int j=-radius;j<=radius;j++)
                for(int i=-radius;i<=radius;i++)
                    if (i*i+j*j <= radius*radius) Pixels[(y+j)*W+x+i]=color;
            }
        }
    }
}
