using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

static class LocalLauncher
{
    static string Quote(string value) => "\""+value+"\"";
    [STAThread]
    static void Main() {
        string root=AppDomain.CurrentDomain.BaseDirectory;
        string mono=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            @"Unity\Hub\Editor\2022.3.62f3c1\Editor\Data\MonoBleedingEdge\bin\mono.exe");
        string service=Path.Combine(root,"WeeklyService","WeeklyServer.exe");
        string content=Path.Combine(root,"SanBuQi_Data","StreamingAssets","Content");
        string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SanBuQi","WeeklyLocal","ledger.json");
        Process server=null;
        try {
            server=Process.Start(new ProcessStartInfo(mono,Quote(service)+" "+Quote(content)+" "+Quote(data)+" --local") {
                UseShellExecute=false,CreateNoWindow=true
            });
            if(server.WaitForExit(900)) throw new IOException("周榜服务启动失败，请确认本机 8731 端口可用。");
            var info=new ProcessStartInfo(Path.Combine(root,"SanBuQi.exe")) {UseShellExecute=false,WorkingDirectory=root};
            info.EnvironmentVariables["SBQ_WEEKLY_PREVIEW"]="1";
            info.EnvironmentVariables["SBQ_WEEKLY_URL"]="http://127.0.0.1:8731/weekly";
            using(var game=Process.Start(info)) game.WaitForExit();
        } catch(Exception e) { MessageBox.Show(e.Message,"三步棋周榜"); }
        finally {if(server!=null){if(!server.HasExited)server.Kill();server.Dispose();}}
    }
}
