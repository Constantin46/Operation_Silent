using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Silencio
{
    public enum ScreenMode { Main, Briefing, Options, Credits, Ranking, Playing, Paused, Lost, Clear, Victory }

    public sealed class Operation : MonoBehaviour
    {
        [SerializeField] TextAsset mission;
        [SerializeField] Shader fieldShader;
        [SerializeField] float interactionRadius = 1.35f;
        public static bool Timed { get; set; }
        public ScreenMode View { get; private set; }
        public int Number { get; private set; }
        public Mission Data { get; private set; }
        public Attempt Run { get; private set; }
        public FieldArt Art { get; private set; }
        public Lookout[] Guards { get; private set; }
        public Device[] Devices { get; private set; }
        public PlayerMotor Agent { get; private set; }
        public Device Target { get; private set; }
        public Records History { get; private set; }
        public int Score { get; private set; }
        public bool MapOnLeft => lens.WorldToViewportPoint(Agent.transform.position).x > .76f;
        public string Message { get; private set; }
        public event Action ViewChanged;
        ScreenMode back;
        Camera lens;
        Hideout cover;
        GameObject gate;
        float messageTime;
        bool loading;
        readonly Collider2D[] nearby = new Collider2D[12];
        ContactFilter2D interactFilter;

        void Awake()
        {
            Time.timeScale = 1;
            Number = gameObject.scene.buildIndex;
            SoundRack.StartAudio();
            lens = new GameObject("Cámara principal", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            lens.tag = "MainCamera";
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = FieldArt.Hex(0x08121e);
            lens.orthographic = true;
            lens.allowHDR = false;
            lens.orthographicSize = 7.3f;
            lens.transform.position = new Vector3(0,0,-10);
            if (mission != null)
            {
                Data = JsonUtility.FromJson<Mission>(mission.text);
                Art = new FieldArt(fieldShader);
                Assemble();
                History = Records.Load(Number);
                History.starts++;
                History.Save(Number);
                Run.Changed += RefreshWorld;
                Run.Finished += Complete;
                Show(ScreenMode.Playing);
                Follow(true);
                Notify(Data.hint, 6);
            }
            else Show(ScreenMode.Main);
            gameObject.AddComponent<ConsoleUI>().Bind(this);
        }

        GameObject At(string label, Vector2 position, int layer = 0)
        {
            var obj = new GameObject(label) { layer = layer };
            obj.transform.SetParent(transform, false);
            obj.transform.position = position;
            return obj;
        }

        void Assemble()
        {
            Vector2 size = new Vector2(Data.width, Data.height);
            Art.Place(At("Planta", size*.5f).transform, Art.Floor(Number, Data.width, Data.height), size, 0);
            foreach (Block b in Data.blocks)
            {
                var obj = At(b.type, b.center, Layers.Solid);
                obj.AddComponent<BoxCollider2D>().size = b.size;
                Art.Place(obj.transform, Art.Block(b), b.size, 5);
                if (b.type == "gate") gate = obj;
            }
            var player = At("Agente", Data.spawn, Layers.Player);
            Agent = player.AddComponent<PlayerMotor>();
            Agent.Setup(Art.Place(player.transform, Art.Icon("player"), Vector2.one*1.14f, 10));
            Guards = new Lookout[Data.patrols.Length];
            bool guarded = false;
            for (int i=0; i<Guards.Length; i++)
            {
                Patrol p = Data.patrols[i];
                guarded |= p.camera;
                var obj = At(p.camera ? "Cámara" : "Guardia", p.points[0], Layers.Guard);
                Guards[i] = obj.AddComponent<Lookout>();
                Guards[i].Setup(p, Art.Place(obj.transform, Art.Icon(p.camera ? "camera" : "guard"), Vector2.one*1.14f, 8), Art.Ink);
            }
            Run = new Attempt(guarded, Timed ? Data.limit : 0);
            Devices = new Device[Data.stations.Length];
            for (int i=0; i<Devices.Length; i++)
            {
                Station station = Data.stations[i];
                var obj = At(station.type, station.position, Layers.Device);
                Devices[i] = Device.Install(obj, station.type);
                Devices[i].Setup(this, station, Art.Place(obj.transform, Art.Icon(station.type), Vector2.one*1.22f, 6));
            }
            interactFilter = new ContactFilter2D { useTriggers = true };
            interactFilter.SetLayerMask(Layers.Usable);
            Physics2D.SyncTransforms();
        }

        void RefreshWorld()
        {
            if (!Run.CameraOn && gate != null && gate.activeSelf)
            {
                gate.SetActive(false);
                foreach (Lookout guard in Guards) if (guard.Data.camera) guard.Shutdown();
            }
            foreach (Device device in Devices) device.Refresh();
        }

        void Complete()
        {
            Agent.Stop();
            Score = History.Register(Run, Data.limit);
            History.Save(Number);
            SoundRack.Play(Run.Won ? Cue.Clear : Cue.Lose);
            Show(!Run.Won ? ScreenMode.Lost :
                Number == SceneManager.sceneCountInBuildSettings-1 ? ScreenMode.Victory : ScreenMode.Clear);
        }

        public void Show(ScreenMode view)
        {
            if (view == ScreenMode.Options) back = View;
            View = view;
            Time.timeScale = view == ScreenMode.Playing || mission == null ? 1 : 0;
            ViewChanged?.Invoke();
        }

        public void Back()
        {
            if (View == ScreenMode.Options) { PlayerPrefs.Save(); Show(back); }
            else if (View == ScreenMode.Paused) Show(ScreenMode.Playing);
            else if (View == ScreenMode.Playing) Show(ScreenMode.Paused);
            else if (mission == null) Show(ScreenMode.Main);
        }

        public void Load(int index)
        {
            if (loading) return;
            loading = true;
            Time.timeScale = 1;
            SceneManager.LoadScene(index);
        }

        public void SetHidden(Hideout spot, bool hide)
        {
            cover = hide ? spot : null;
            Agent.Conceal(hide);
            Run.Hide(hide);
        }

        public void Notify(string message, float seconds = 2.5f)
        {
            Message = message;
            messageTime = seconds;
        }

        Device Nearest()
        {
            if (cover != null) return cover;
            Vector2 origin = Agent.Position;
            int count = Physics2D.OverlapCircle(origin, interactionRadius, interactFilter, nearby);
            float best = interactionRadius * interactionRadius;
            Device closest = null;
            for (int i=0; i<count; i++)
            {
                var candidate = nearby[i].GetComponent<Device>();
                float sqr = (origin - candidate.Position).sqrMagnitude;
                if (sqr > best || Physics2D.Linecast(origin, candidate.Position, Layers.Walls).collider != null) continue;
                best = sqr;
                closest = candidate;
            }
            return closest;
        }

        void Update()
        {
            if (loading) return;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) { Back(); return; }
            if (View != ScreenMode.Playing) return;
            float dt = Time.deltaTime;
            if (messageTime > 0 && (messageTime -= dt) <= 0) Message = null;
            Target = Nearest();
            if (Target != null && keys != null && keys.eKey.wasPressedThisFrame)
            {
                Target.Use();
                if (Run.Ended) return;
                Target = Nearest();
            }
            if (!Run.Hidden) Agent.ReadInput(keys);
            bool seen = false;
            foreach (Lookout guard in Guards) seen |= guard.Step(dt, Agent.Position, Run.Hidden);
            if (seen && Run.Exposure == 0) SoundRack.Play(Cue.Alert);
            Run.Tick(dt, seen);
        }

        void LateUpdate()
        {
            if (View == ScreenMode.Playing) Follow(false);
        }

        void Follow(bool instant)
        {
            float h = lens.orthographicSize;
            float w = Mathf.Min(Data.width*.5f, h*lens.aspect);
            Vector3 p = Agent.transform.position;
            p.x = Mathf.Clamp(p.x, w-.6f, Data.width-w+.6f);
            p.y = Mathf.Clamp(p.y+0.35f, h-1.6f, Data.height-h+1.9f);
            p.z = -10;
            lens.transform.position = instant ? p : Vector3.Lerp(lens.transform.position, p, 1-Mathf.Exp(-9*Time.deltaTime));
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && View == ScreenMode.Playing) Show(ScreenMode.Paused);
        }

        void OnDestroy()
        {
            if (Run != null) { Run.Changed -= RefreshWorld; Run.Finished -= Complete; }
            Art?.Release();
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (Application.isPlaying || mission == null) return;
            var plan = JsonUtility.FromJson<Mission>(mission.text);
            Gizmos.color = Color.gray;
            foreach (var b in plan.blocks) Gizmos.DrawCube(b.center, b.size);
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(plan.spawn,.35f);
            foreach (var s in plan.stations)
            {
                Gizmos.DrawWireCube(s.position, Vector3.one);
                if (s.type != "radio") continue;
                var last = plan.patrols[s.guard].points[0];
                foreach (var p in s.route) { Gizmos.DrawLine(last,p); last=p; }
            }
            Gizmos.color = Color.yellow;
            foreach (var g in plan.patrols)
            {
                Gizmos.DrawWireSphere(g.points[0],g.range);
                for (int i=0;i<g.points.Length;i++) Gizmos.DrawLine(g.points[i],g.points[(i+1)%g.points.Length]);
            }
        }
#endif
    }
}
