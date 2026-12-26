using System;
using Silencio;

public static class Pruebas
{
    static int checks;
    static void Check(bool ok,string label)
    {
        if (!ok) throw new Exception(label);
        checks++;
    }

    public static void Main()
    {
        var a=new Attempt(true,0);
        int events=0;
        a.Finished+=()=>events++;
        Check(!a.Exit() && !a.Collect(),"cámara bloquea");
        a.Tick(.8f,true);
        Check(!a.Ended && a.Suspected,"sospecha");
        a.Tick(.02f,false);
        Check(a.Exposure==0,"pierde visión");
        a.Tick(.65f,true);
        a.Hide(true);
        a.Tick(3,true);
        Check(!a.Ended && a.Exposure==0,"oculto");
        a.Hide(false);
        a.Tick(.5f,true);
        a.Tick(0,false);
        Check(a.Exposure==.5f,"pausa");
        a.Tick(.5f,true);
        a.Tick(1,true);
        Check(a.Ended && !a.Won && events==1,"derrota una vez");
        a=new Attempt(true,0);
        Check(!a.Hidden && !a.HasItem && a.CameraOn && a.Elapsed==0 && !a.Suspected,"reinicio");
        a.DisableCamera();
        Check(!a.CameraOn && !a.Exit(),"todavía sin documentos");
        Check(a.Collect() && !a.Collect() && a.Exit() && a.Won && !a.Exit(),"extracción única");
        var b=new Attempt(false,180);
        b.Tick(179,false);
        Check(!b.Timeout,"tiempo disponible");
        b.Tick(1,false);
        Check(b.Timeout && !b.Won && b.Ended,"límite");
        var d=new Diversion();
        Check(!d.Begin(0) && d.Begin(3) && !d.Begin(1),"bloqueo de radio");
        d.Arrive(); d.Arrive(); d.Arrive();
        d.Wait(1.95f);
        Check(d.State==GuardState.Wait,"espera");
        d.Wait(.06f);
        Check(d.State==GuardState.Return && d.Index==1,"regreso inverso");
        d.Arrive(); d.Arrive();
        Check(d.Busy && d.Index==-1 && !d.Begin(1),"regreso al punto guardado");
        d.Arrive();
        Check(!d.Busy && d.Begin(1),"radio reutilizable");
        d.Arrive(); d.Wait(2);
        Check(d.Index==-1 && d.Busy,"ruta de un solo punto");
        d.Arrive();
        Check(!d.Busy,"vuelve al puesto");
        var history=new Records();
        foreach (int duration in new[]{140,150,152,90,120,98,90})
        {
            var win=new Attempt(false,180);
            win.Tick(duration,false);
            win.Collect(); win.Exit();
            int score=history.Register(win,180);
            if(duration==140) Check(score==1900,"puntuación");
        }
        Check(history.times[0]==90 && history.times[1]==90 && history.times[2]==98 && history.times[3]==120 && history.times[4]==140 && history.medals==7,"cinco mejores y retos");
        Check(history.Register(b,180)==0 && history.expired==1 && history.victories==7,"fallo sin marca");
        Console.WriteLine(checks+" comprobaciones correctas.");
    }
}
