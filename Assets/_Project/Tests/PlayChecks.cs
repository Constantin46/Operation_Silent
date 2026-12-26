#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Silencio
{
    // La prueba aísla las estadísticas antes de entrar en las escenas.
    public sealed class PlayChecks : MonoBehaviour
    {
        const string Flag = "Silencio.check";

        [MenuItem("Silencio/Probar recorrido en Play")]
        static void Request()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Flag,true);
            EditorApplication.isPlaying=true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Enter()
        {
            if (!SessionState.GetBool(Flag,false)) return;
            SessionState.SetBool(Flag,false);
            var obj = new GameObject("Pruebas del prototipo");
            DontDestroyOnLoad(obj);
            Records.Testing = true;
            obj.AddComponent<PlayChecks>();
        }

        static void Check(bool value, string label)
        {
            if (!value) throw new Exception("Fallo en prueba: " + label);
        }

        static T Get<T>(Operation op) where T : Device
        {
            foreach (var device in op.Devices) if (device is T item) return item;
            throw new Exception("Falta " + typeof(T).Name);
        }

        IEnumerator Start()
        {
            yield return null;
            Operation op = FindFirstObjectByType<Operation>();
            Check(op.View == ScreenMode.Main,"menú");
            op.Show(ScreenMode.Briefing);
            Operation.Timed = false;
            for (int level=1;level<=3;level++)
            {
                yield return SceneManager.LoadSceneAsync(level);
                yield return null;
                op = FindFirstObjectByType<Operation>();
                Check(op.Number == level && op.View == ScreenMode.Playing,"nivel");
                if (level == 1)
                {
                    var sight = op.Guards[0].GetComponent<SightCone>();
                    Check(sight.Sees(new Vector2(6,3), Vector2.right, new Vector2(7,3)), "visión directa");
                    Check(!sight.Sees(new Vector2(6,3), Vector2.right, new Vector2(11,3)), "muro bloquea visión");
                    Check(!sight.Sees(new Vector2(6,3), Vector2.right, new Vector2(5,3)), "espalda");
                }
                op.Show(ScreenMode.Paused);
                float elapsed = op.Run.Elapsed;
                yield return new WaitForSecondsRealtime(.1f);
                Check(op.Run.Elapsed == elapsed && Time.timeScale==0,"pausa");
                op.Back();
                Get<Door>(op).Use();
                Check(!op.Run.Ended,"salida sin objeto");
                var hiding = Get<Hideout>(op);
                hiding.Use();
                op.Run.Tick(.5f,true);
                Check(op.Run.Hidden && op.Run.Exposure==0,"escondite");
                Get<Radio>(op).Use();
                var watcher = op.Guards[Array.Find(op.Data.stations,s=>s.type=="radio").guard];
                Check(watcher.Busy,"radio");
                for (int i=0;i<2000 && watcher.Busy;i++) watcher.Step(.02f,op.Agent.Position,true);
                Check(!watcher.Busy,"regreso");
                hiding.Use();
                if (level==3)
                {
                    Get<SwitchPanel>(op).Use();
                    Check(!op.Run.CameraOn && Array.TrueForAll(op.Guards,g=>!g.Data.camera || !g.Active),"interruptor");
                }
                Get<Pickup>(op).Use();
                Check(op.Run.HasItem,"recogida");
                op.Run.Tick(1,true);
                Check(op.View==ScreenMode.Lost,"derrota");
                yield return SceneManager.LoadSceneAsync(level);
                yield return null;
                op = FindFirstObjectByType<Operation>();
                Check(!op.Run.HasItem && op.Run.CameraOn==(level==3) && !op.Run.Ended && !op.Run.Hidden,"reinicio");
                if (level==3) Get<SwitchPanel>(op).Use();
                Get<Pickup>(op).Use();
                Get<Door>(op).Use();
                Check(op.View==(level==3 ? ScreenMode.Victory : ScreenMode.Clear),"victoria");
            }
            Debug.Log("Silencio: recorrido de prueba completado en las cuatro escenas.");
            EditorApplication.isPlaying=false;
        }

        void OnDestroy()
        {
            Records.Testing = false;
            for(int i=1;i<=3;i++) PlayerPrefs.DeleteKey("test.mission.v1."+i);
        }
    }
}
#endif
