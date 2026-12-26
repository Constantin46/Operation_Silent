using UnityEngine;

namespace Silencio
{
    // Coordenadas virtuales 1600 x 900: el mismo panel sirve para ventana y pantalla completa.
    public sealed class ConsoleUI : MonoBehaviour
    {
        static readonly Color Ink = FieldArt.Hex(0x08121e), Panel = FieldArt.Hex(0x102331);
        static readonly Color Sea = FieldArt.Hex(0x53eed0), White = FieldArt.Hex(0xe4f1ef);
        static readonly Color Muted = FieldArt.Hex(0x9ab3bf), Red = FieldArt.Hex(0xff785c);
        static readonly Color Yellow = FieldArt.Hex(0xffcf57), Lilac = FieldArt.Hex(0xd4a0ff);
        static readonly string[] Names = { "Patio exterior", "Almacén de seguridad", "Centro de control" };
        Operation game;
        GUIStyle type;
        string status, caption, timeText;
        int previousSecond = -1;
        Records[] board;
        Texture2D radar;
        int page;
        int drag;

        public void Bind(Operation owner)
        {
            game = owner;
            game.ViewChanged += RefreshScreen;
            if (game.Run != null)
            {
                game.Run.Changed += Inventory;
                caption = "0" + game.Number + "   /   " + game.Data.title.ToUpperInvariant();
                Inventory();
            }
            else radar = MakeRadar();
            RefreshScreen();
        }

        void RefreshScreen()
        {
            drag = 0;
            if (game.View == ScreenMode.Ranking)
                board = new [] { Records.Load(1), Records.Load(2), Records.Load(3) };
        }

        void Inventory()
        {
            bool docs = game.Data.requiredItem == "docs";
            status = (docs ? "Documentos" : "Tarjeta") + (game.Run.HasItem ? "   1/1" : "   0/1");
            if (docs) status += game.Run.CameraOn ? "     Cámara activa" : "     Cámara apagada";
        }

        void OnDestroy()
        {
            if (radar != null) Destroy(radar);
            if (game == null) return;
            game.ViewChanged -= RefreshScreen;
            if (game.Run != null) game.Run.Changed -= Inventory;
        }

        static Texture2D MakeRadar()
        {
            const int n = 640;
            var t = new Texture2D(n,n,TextureFormat.RGBA32,false);
            var pixels = new Color32[n*n];
            for (int j=0;j<n;j++)
            for (int i=0;i<n;i++)
            {
                int x=i-n/2,y=j-n/2;
                float r=Mathf.Sqrt(x*x+y*y);
                if (r>300) continue;
                float a=Mathf.Atan2(y,x);
                bool mark = r>285 && Mathf.Abs(Mathf.Sin(a*72))<.19f;
                bool ring = r%72<1.6f || r>298 || mark;
                bool grid = x%36==0 || y%36==0;
                pixels[j*n+i] = ring ? FieldArt.Hex(0x285657) : grid ? FieldArt.Hex(0x15383e) : FieldArt.Hex(0x0b222d);
            }
            t.SetPixels32(pixels); t.Apply(false,true);
            return t;
        }

        void OnGUI()
        {
            if (game == null) return;
            if (type == null)
            {
                type = new GUIStyle(GUI.skin.label) { wordWrap=true, richText=false, padding=new RectOffset() };
                type.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            Matrix4x4 old = GUI.matrix;
            float scale = Mathf.Min(Screen.width/1600f, Screen.height/900f);
            float dx = (Screen.width/scale-1600)*.5f, dy=(Screen.height/scale-900)*.5f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(dx*scale,dy*scale,0),Quaternion.identity,new Vector3(scale,scale,1));
            if (game.View == ScreenMode.Playing) Hud();
            else
            {
                Box(-dx,-dy,1600+dx*2,900+dy*2,game.Run==null ? Ink : new Color(.02f,.06f,.10f,.87f));
                if (game.Run == null) Background();
                switch (game.View)
                {
                    case ScreenMode.Main: Main(); break;
                    case ScreenMode.Briefing: Briefing(); break;
                    case ScreenMode.Ranking: Ranking(); break;
                    case ScreenMode.Options: Options(); break;
                    case ScreenMode.Credits: Credits(); break;
                    case ScreenMode.Paused: Pause(); break;
                    default: Results(); break;
                }
            }
            GUI.matrix=old;
        }

        static void Box(float x,float y,float w,float h,Color c)
        {
            if (Event.current.type != EventType.Repaint || w<=0 || h<=0) return;
            GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void Text(float x,float y,float w,float h,string s,int size,Color c,bool bold=false,bool center=false)
        {
            if (Event.current.type != EventType.Repaint) return;
            type.fontSize=size;
            type.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            type.alignment=center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            type.normal.textColor=c;
            GUI.Label(new Rect(x,y,w,h),s,type);
        }

        bool Button(int x,int y,int w,string s,bool primary=false)
        {
            Rect area = new Rect(x,y,w,54);
            bool hover = area.Contains(Event.current.mousePosition);
            Box(x,y,w,54,hover ? White : primary ? Sea : (Color)FieldArt.Hex(0x1b3544));
            Box(x,y,4,54,primary || hover ? Yellow : Sea);
            Text(x+22,y,w-45,54,s,22,hover || primary ? Ink : White,true);
            Text(x+w-34,y,26,54,">",20,hover || primary ? Ink : Sea,true);
            if (!GUI.Button(area,GUIContent.none,GUIStyle.none)) return false;
            SoundRack.Play(Cue.Click);
            return true;
        }

        void Background()
        {
            Box(72,73,1456,2,Panel);
            Box(72,822,1456,2,Panel);
            Text(74,22,720,42,"OS    /    UNIDAD DE INFILTRACIÓN",17,Sea,true);
            Text(1322,22,225,42,"ARCHIVO   046   /   03",16,Muted);
            Text(74,836,780,36,"WASD o flechas   ·   Mover       E   ·   Interactuar       Esc   ·   Pausa",18,Muted);
            Text(1322,836,225,36,"PROTOTIPO    /    0.1",16,Muted);
        }

        void Main()
        {
            Text(133,125,625,52,"O P E R A C I Ó N",37,White,true);
            Text(124,168,690,144,"SILENCIO",118,Sea,true);
            Text(135,313,570,40,"Tres sectores. Un objetivo. Sin dejar rastro.",23,Muted);
            if (Button(135,400,445,"Jugar",true)) game.Show(ScreenMode.Briefing);
            if (Button(135,469,445,"Mejores tiempos y retos")) game.Show(ScreenMode.Ranking);
            if (Button(135,538,445,"Opciones")) game.Show(ScreenMode.Options);
            if (Button(135,607,445,"Créditos")) game.Show(ScreenMode.Credits);
            if (Button(135,676,445,"Salir"))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
            GUI.DrawTexture(new Rect(787,119,640,640),radar);
            var pivot = new Vector2(1107,439);
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(Time.unscaledTime*29,pivot);
            Box(1107,438,283,2,Sea);
            GUI.matrix=old;
            for (int i=0;i<5;i++)
            {
                Box(962+i*39,539-i*35,34,4,Sea);
                Box(992+i*39,504-i*35,4,36,Sea);
            }
            Dot(961,541,Sea); Dot(1152,365,Yellow); Dot(1215,501,Red); Dot(1002,342,Red);
            Text(1158,323,256,38,"03  /  EXTRACCIÓN",15,Yellow,true);
            Text(866,549,160,40,"01  /  ACCESO",15,Sea,true);
            Text(958,746,300,32,"SEÑAL   /   ESTABLE",15,Sea,true,true);
        }

        static void Dot(float x,float y,Color c)
        {
            Box(x-10,y-10,20,20,Ink); Box(x-6,y-6,12,12,c);
        }

        void Header(string title,string hint)
        {
            Box(400,130,800,640,Panel);
            Box(400,130,800,4,Sea);
            Text(453,162,700,34,hint,17,Sea,true);
            Text(450,197,705,72,title,44,White,true);
        }

        void Briefing()
        {
            Header("Infiltración","INFORME DE MISIÓN   /   01");
            Text(453,282,688,125,"Unos documentos confidenciales están a punto de salir de la base. Infíltrate en el patio, cruza el almacén y recupera los documentos del centro de control sin ser descubierto.",24,White);
            Text(453,415,695,78,"Azul: escondite. Violeta: radio o interruptor. Amarillo: objetivo. Verde: salida. Evita permanecer un segundo en los conos.",21,Muted);
            if (Button(453,515,694,Operation.Timed ? "Contrarreloj: sí   /   03:00 por nivel" : "Contrarreloj: no   /   Sin límite"))
                Operation.Timed = !Operation.Timed;
            if (Button(453,596,694,"Comenzar",true)) game.Load(1);
            if (Button(453,665,694,"Volver")) game.Back();
        }

        void Credits()
        {
            Header("Créditos","OPERACIÓN SILENCIO   /   0.1");
            Text(453,287,690,74,"Constantin",34,White,true);
            Text(453,372,690,204,"Prototipo de sigilo en Unity 6.3.\n\nProgramación y documentación con ayuda de ChatGPT. Gráficos geométricos y sonidos de prueba creados por código con asistencia de IA.\n\nMotor y fuente integrada: Unity Technologies.",22,Muted);
            if (Button(453,663,694,"Volver",true)) game.Back();
        }

        float Slider(int row,int y,string label,float value)
        {
            Text(454,y,470,40,label,24,White,true);
            Text(1032,y,122,40,Mathf.RoundToInt(value*100)+" %",22,Sea,true,true);
            var e=Event.current;
            Rect track = new Rect(454,y+45,690,46);
            if (e.type==EventType.MouseDown && track.Contains(e.mousePosition)) drag=row;
            if (drag==row && (e.type==EventType.MouseDown || e.type==EventType.MouseDrag))
            {
                value=Mathf.Clamp01((e.mousePosition.x-454)/690f);
                e.Use();
            }
            if (drag==row && e.type==EventType.MouseUp)
            {
                drag=0;
                PlayerPrefs.Save();
                if (row==2) SoundRack.Play(Cue.Collect);
                e.Use();
            }
            Box(454,y+64,690,8,Ink); Box(454,y+64,690*value,8,Sea);
            Box(448+690*value,y+55,12,26,White);
            return value;
        }

        void Options()
        {
            Header("Opciones","CONFIGURACIÓN   /   AUDIO");
            float music=Slider(1,326,"Música",SoundRack.Music);
            float effects=Slider(2,465,"Efectos",SoundRack.Effects);
            if (music!=SoundRack.Music || effects!=SoundRack.Effects) SoundRack.Volumes(music,effects);
            if (Button(453,663,694,"Volver",true)) game.Back();
        }

        void Pause()
        {
            Header("En pausa",caption);
            if (Button(453,315,694,"Reanudar",true)) game.Back();
            if (Button(453,400,694,"Reiniciar nivel")) game.Load(game.Number);
            if (Button(453,485,694,"Opciones")) game.Show(ScreenMode.Options);
            if (Button(453,570,694,"Menú principal")) game.Load(0);
        }

        void Results()
        {
            var run = game.Run;
            bool final = game.View==ScreenMode.Victory;
            Header(run.Won ? final ? "Misión cumplida" : "Nivel superado" : run.Timeout ? "Tiempo agotado" : "Te han descubierto",caption);
            Text(453,290,695,56,"Tiempo   "+Records.Clock(run.Elapsed)+"      /      "+game.Score+" puntos",27,White,true);
            Text(453,355,695,48,game.History.victories>0 ? "Récord personal   "+Records.Clock(game.History.times[0]) : "Sin marca registrada",21,Muted);
            string feedback = run.Suspected ? "Has levantado sospechas." : "Fantasma";
            if (run.Elapsed<=120) feedback += run.Suspected ? "   /   Veloz" : "   /   Veloz   /   Experto";
            Text(453,408,693,69,run.Won ? feedback : "Observa las patrullas y aprovecha las coberturas.",23,run.Won ? Sea : Red);
            if (Button(453,504,694,!run.Won ? "Reintentar" : final ? "Volver a jugar" : "Siguiente nivel",true))
                game.Load(!run.Won ? game.Number : final ? 1 : game.Number+1);
            if (run.Won && Button(453,573,694,"Repetir nivel")) game.Load(game.Number);
            if (Button(453,642,694,"Menú principal")) game.Load(0);
        }

        void Ranking()
        {
            var r=board[page];
            Header(Names[page],"MEJORES TIEMPOS LOCALES   /   0"+(page+1));
            for (int i=0;i<5;i++)
            {
                int y=270+i*39;
                Text(454,y,85,36,"0"+(i+1),19,Sea,true);
                Text(560,y,555,36,r.times[i]==0 ? "Sin marca" : Records.Clock(r.times[i])+"             "+r.scores[i]+" puntos",21,White);
            }
            Text(453,470,696,53,"Intentos: "+r.starts+"     Éxitos: "+r.victories+"     Detección: "+r.spotted+"     Tiempo agotado: "+r.expired,18,Muted);
            Text(453,520,696,38,"Máxima puntuación: "+r.bestScore+"    /    Retos conseguidos:",18,White,true);
            Text(453,558,196,40,"Veloz (2 min)",17,(r.medals&1)>0 ? Sea : Muted);
            Text(641,558,264,40,"Fantasma (sin sospechas)",17,(r.medals&2)>0 ? Sea : Muted);
            Text(928,558,220,40,"Experto (ambos)",17,(r.medals&4)>0 ? Sea : Muted);
            if (Button(453,615,335,"Cambiar nivel")) page=(page+1)%3;
            if (r.victories>0 && Button(808,615,339,"Repetir nivel",true)) game.Load(page+1);
            if (Button(453,688,694,"Volver")) game.Back();
        }

        void Hud()
        {
            var run=game.Run;
            Box(26,22,825,95,Ink);
            Box(26,22,4,95,Sea);
            Text(51,29,770,33,caption,18,Sea,true);
            Text(51,58,787,51,game.Data.objective,21,White);
            Box(875,22,390,95,Ink);
            Text(896,29,350,43,run.Hidden ? "OCULTO" : run.Exposure>0 ? "DETECCIÓN" : "SIN ALERTAS",19,run.Exposure>0 ? Red : Sea,true);
            Box(897,80,345,10,Panel); Box(897,80,345*run.Exposure,10,Red);
            int seconds=run.Limit>0 ? Mathf.CeilToInt(run.Limit-run.Elapsed) : (int)run.Elapsed;
            if (seconds!=previousSecond)
            {
                previousSecond=seconds;
                timeText=(seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
            }
            Box(1288,22,286,95,Ink);
            Text(1297,31,266,30,run.Limit>0 ? "TIEMPO RESTANTE" : "TIEMPO",16,Muted,true,true);
            Text(1297,57,266,50,timeText,32,run.Limit>0 && seconds<30 ? Red : White,true,true);
            int inventoryX = game.MapOnLeft ? 1151 : 26;
            Box(inventoryX,812,423,65,Ink);
            Text(inventoryX+20,818,392,50,status,19,White,true);
            if (game.Message!=null)
            {
                Box(305,130,950,45,Ink);
                Text(308,132,944,41,game.Message,20,Yellow,true,true);
            }
            if (game.Target!=null)
            {
                Box(532,776,536,60,Ink);
                Box(532,834,536,3,Sea);
                Text(536,777,528,55,game.Target.Prompt,24,Sea,true,true);
            }
            Map();
        }

        void Map()
        {
            Mission d=game.Data;
            float k=252f/d.width, left=game.MapOnLeft ? 40 : 1308, bottom=854;
            Box(left-12,bottom-d.height*k-12,276,d.height*k+24,Ink);
            foreach (var b in d.blocks)
            {
                if (b.type=="gate" && !game.Run.CameraOn) continue;
                Box(left+(b.center.x-b.size.x*.5f)*k,bottom-(b.center.y+b.size.y*.5f)*k,b.size.x*k,b.size.y*k,FieldArt.Hex(0x49606e));
            }
            foreach (var s in game.Devices)
            {
                if (!s.gameObject.activeSelf) continue;
                Color c=s is Pickup ? Yellow : s is Door ? Sea : s is Hideout ? (Color)FieldArt.Hex(0x71bcff) : Lilac;
                Box(left+s.Position.x*k-3,bottom-s.Position.y*k-3,6,6,c);
            }
            foreach (var g in game.Guards)
                if (g.Active) Box(left+g.Position.x*k-2,bottom-g.Position.y*k-2,5,5,Red);
            Vector2 a=game.Agent.Position;
            Box(left+a.x*k-5,bottom-a.y*k-5,10,10,Ink);
            Box(left+a.x*k-4,bottom-a.y*k-4,8,8,White);
        }
    }
}
