// Lanzador para Windows x64 y .NET Framework 4.x. No requiere permisos de administrador.
// No se incluye en el juego. La revisión de referencia contiene el proyecto de Unity.
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;

internal static class Iniciar
{
    const string Repo = "https://github.com/Constantin46/Operation_Silent.git";
    const string Branch = "prototipo/unity63-sigilo";
    const string Revision = "c8327f668adf607ccb297f60028bced0fbba2d93";
    static string root, git;

    static int Main(string[] args)
    {
        try
        {
            Console.WriteLine("OPERACION SILENCIO  |  Preparar, compilar y jugar");
            root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Documents", "GitHub", "Operation_Silent");
            git = BuscarGit();
            Preparar();
            Console.WriteLine("Proyecto: " + root);
            string editor = BuscarEditor(args);
            Compilar(editor);
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine("\n" + ex.Message);
            Console.WriteLine("Pulsa Intro para cerrar.");
            if (!Console.IsInputRedirected) Console.ReadLine();
            return 1;
        }
    }

    static string BuscarGit()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var rutas = new List<string> {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Git","cmd","git.exe"),
            Path.Combine(local,"Programs","Git","cmd","git.exe")
        };
        string desktop = Path.Combine(local,"GitHubDesktop");
        if (Directory.Exists(desktop))
            foreach (string version in Directory.GetDirectories(desktop,"app-*").OrderByDescending(x=>x))
                rutas.Add(Path.Combine(version,"resources","app","git","cmd","git.exe"));
        foreach (string folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            if (Path.IsPathRooted(folder.Trim('"'))) rutas.Add(Path.Combine(folder.Trim('"'),"git.exe"));
        string found = rutas.FirstOrDefault(File.Exists);
        if (found==null) throw new Exception("No encuentro Git para Windows ni el Git de GitHub Desktop.");
        return found;
    }

    static string BuscarEditor(string[] args)
    {
        Console.WriteLine("[2/3] Buscando Unity 6.3...");
        var routes = new List<string>();
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            if (drive.DriveType!=DriveType.Fixed || !drive.IsReady) continue;
            foreach (string rel in new[]{"Program Files/Unity/Hub/Editor", "Unity/Hub/Editor", "Unity/Editors", "Unity"})
            {
                string folder = Path.Combine(drive.RootDirectory.FullName,rel);
                if (!Directory.Exists(folder)) continue;
                try {
                    routes.AddRange(Directory.GetDirectories(folder,"6000.3.*").Select(d=>Path.Combine(d,"Editor","Unity.exe")));
                } catch (UnauthorizedAccessException) { }
            }
        }
        string editor = args.Length==1 ? args[0] : routes.Where(File.Exists)
            .OrderByDescending(p=>FileVersionInfo.GetVersionInfo(p).FileBuildPart).FirstOrDefault();
        if (editor==null)
        {
            Console.WriteLine("Indica la ruta de Unity.exe de Unity 6.3 o arrastra el archivo a esta ventana.");
            editor=(Console.ReadLine() ?? "").Trim().Trim('"');
        }
        if (!File.Exists(editor) || !Path.GetFileName(editor).Equals("Unity.exe",StringComparison.OrdinalIgnoreCase))
            throw new Exception("Falta Unity 6.3. Instala y activa el editor en Unity Hub y vuelve a abrir este lanzador.");
        var version=FileVersionInfo.GetVersionInfo(editor);
        if (version.FileMajorPart!=6000 || version.FileMinorPart!=3)
            throw new Exception("Se necesita Unity 6000.3.x. Editor detectado: "+version.FileVersion);
        return editor;
    }

    static string Git(string arguments, string directory = null)
    {
        var info = new ProcessStartInfo(git,arguments) {
            WorkingDirectory=directory ?? root, UseShellExecute=false, RedirectStandardOutput=true
        };
        using (var proc = Process.Start(info))
        {
            string result=proc.StandardOutput.ReadToEnd().Trim();
            proc.WaitForExit();
            if (proc.ExitCode!=0) throw new Exception("Git no pudo completar: git "+arguments);
            return result;
        }
    }

    internal static void Preparar()
    {
        Console.WriteLine("[1/3] Comprobando el proyecto local...");
        string parent=Path.GetDirectoryName(root);
        if (!Directory.Exists(root) || !Directory.EnumerateFileSystemEntries(root).Any())
        {
            Directory.CreateDirectory(parent);
            Git("clone --branch "+Branch+" "+Repo+" Operation_Silent", parent);
        }
        if (!Directory.Exists(Path.Combine(root,".git")) && !File.Exists(Path.Combine(root,".git")))
            throw new Exception("La carpeta ya contiene archivos y no es un repositorio. No se ha sustituido.");
        string url=Git("remote get-url origin").TrimEnd('/');
        if (!Regex.IsMatch(url,@"^(https://github\.com/|git@github\.com:|ssh://git@github\.com/)Constantin46/Operation_Silent(\.git)?$", RegexOptions.IgnoreCase))
            throw new Exception("La carpeta pertenece a otro repositorio. No se ha modificado.");
        if (File.Exists(Path.Combine(root,"Temp","UnityLockfile")))
            throw new Exception("El proyecto parece abierto en Unity. Cierra el editor antes de compilar.");
        if (Git("branch --show-current")!=Branch)
        {
            if (Git("status --porcelain --untracked-files=normal").Length!=0)
                throw new Exception("Hay cambios locales. Guardalos antes de cambiar de rama. No se ha descartado nada.");
            Git("fetch origin refs/heads/"+Branch+":refs/remotes/origin/"+Branch);
            if (Git("branch --list "+Branch).Length==0)
                Git("switch --track origin/"+Branch);
            else
                Git("switch "+Branch);
        }
        Git("merge-base --is-ancestor "+Revision+" HEAD");
        if (!File.Exists(Path.Combine(root,"Assets","_Project","Scenes","MainMenu.unity")))
            throw new Exception("No se encuentra la escena principal del prototipo.");
    }

    internal static void Compilar(string editor)
    {
        Console.WriteLine("[3/3] Compilando para Windows. La primera importacion puede tardar varios minutos.");
        string log=Path.Combine(root,"Compilacion.log");
        string output=Path.Combine(root,"Builds","Windows","OperacionSilencio.exe");
        Console.WriteLine("Registro: "+log);
        string flags="-batchmode -quit -projectPath \""+root+"\" -buildTarget Win64 "+
            "-executeMethod Silencio.Editor.WindowsBuild.Build -logFile \""+log+"\"";
        var options=new ProcessStartInfo(editor,flags) { WorkingDirectory=root, UseShellExecute=false };
        using (var proc=Process.Start(options))
        {
            proc.WaitForExit();
            if (proc.ExitCode!=0 || !File.Exists(output) || !File.Exists(log) ||
                !File.ReadLines(log).Any(line=>line.Contains("terminada: ") && line.Contains("OperacionSilencio.exe")))
            {
                if (File.Exists(log))
                {
                    foreach (string line in File.ReadLines(log).Where(s=>s.IndexOf("error",StringComparison.OrdinalIgnoreCase)>=0).Take(8))
                        Console.WriteLine(line);
                }
                throw new Exception("La compilacion no se ha confirmado. Revisa Compilacion.log y la licencia de Unity Hub.");
            }
        }
        Console.WriteLine("Iniciando "+output);
        Process.Start(new ProcessStartInfo(output) { WorkingDirectory=Path.GetDirectoryName(output),UseShellExecute=false });
    }
}
