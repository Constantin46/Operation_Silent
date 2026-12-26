using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Silencio.Editor
{
    public static class WindowsBuild
    {
        const string Home = "Assets/_Project/Scenes/MainMenu.unity";
        static readonly string[] Scenes = { Home, "Assets/_Project/Scenes/Level1_Patio.unity",
            "Assets/_Project/Scenes/Level2_Almacen.unity", "Assets/_Project/Scenes/Level3_CentroControl.unity" };

        [InitializeOnLoadMethod]
        static void StartEditor()
        {
            if (!Application.isBatchMode) EditorApplication.delayCall += OpenOnFirstImport;
        }

        static void OpenOnFirstImport()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool("OS.opened", false)) return;
            SessionState.SetBool("OS.opened", true);
            Scene active = SceneManager.GetActiveScene();
            if (active.isLoaded && !active.isDirty && string.IsNullOrEmpty(active.path) && SceneManager.sceneCount == 1)
                EditorSceneManager.OpenScene(Home);
        }

        [MenuItem("Silencio/Comprobar proyecto")]
        public static void Validate()
        {
            if (!EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).SequenceEqual(Scenes))
                throw new InvalidOperationException("Revisa el orden de las cuatro escenas en Perfiles de compilación.");
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset pipeline)
                || !(pipeline.rendererDataList[0] is Renderer2DData))
                throw new InvalidOperationException("Falta la configuración de URP 2D.");
            if (LayerMask.NameToLayer("Solid") != Layers.Solid || LayerMask.NameToLayer("Device") != Layers.Device)
                throw new InvalidOperationException("Faltan las capas de física.");
            foreach (string path in Scenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    throw new InvalidOperationException("No se encontró " + path);
            }
            Debug.Log("Silencio: escenas, capas y URP 2D configurados.");
        }

        [MenuItem("Silencio/Compilar Windows x64")]
        public static void Build()
        {
            Validate();
            Directory.CreateDirectory("Builds/Windows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = Scenes, target = BuildTarget.StandaloneWindows64,
                locationPathName = "Builds/Windows/OperacionSilencio.exe", options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Error al compilar: " + report.summary.totalErrors + " errores.");
            Debug.Log("Compilación terminada: " + report.summary.outputPath);
        }
    }
}
