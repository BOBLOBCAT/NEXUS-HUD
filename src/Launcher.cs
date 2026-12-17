using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Nexus.Radial;
public sealed class Launcher
{
    private record StartEntry(string Name,string AppID);
    private Task<List<StartEntry>>? _catalog;
    public void Refresh()=>_catalog=ReadCatalog();
    private static async Task<List<StartEntry>> ReadCatalog()
    {
        try {
            var psi=new ProcessStartInfo("powershell.exe"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            psi.ArgumentList.Add("-NoProfile"); psi.ArgumentList.Add("-NonInteractive"); psi.ArgumentList.Add("-Command"); psi.ArgumentList.Add("[Console]::OutputEncoding=[System.Text.Encoding]::UTF8; Get-StartApps | Select-Object Name,AppID | ConvertTo-Json -Compress");
            psi.StandardOutputEncoding=System.Text.Encoding.UTF8;
            using var p=Process.Start(psi)!; var output=p.StandardOutput.ReadToEndAsync(); var errors=p.StandardError.ReadToEndAsync();
            using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(12));
            try{await p.WaitForExitAsync(timeout.Token);}catch{try{p.Kill(true);}catch{} return new();}
            string json=await output; await errors; if(p.ExitCode!=0||string.IsNullOrWhiteSpace(json))return new();
            return JsonSerializer.Deserialize<List<StartEntry>>(json.TrimStart().StartsWith("[")?json:"["+json+"]")??new();
        }catch{return new();}
    }
    public async Task<string?> Launch(AppItem app)
    {
        try {
            string target=Environment.ExpandEnvironmentVariables(app.Target);
            if(app.Kind=="start") {
                _catalog??=ReadCatalog(); var entries=await _catalog;
                var entry=entries.FirstOrDefault(x=>string.Equals(x.Name,target,StringComparison.OrdinalIgnoreCase))??entries.FirstOrDefault(x=>string.Equals(x.AppID,target,StringComparison.OrdinalIgnoreCase));
                // A prefix match is accepted only when unambiguous (e.g. "Terminal").
                if(entry==null){var matches=entries.Where(x=>x.Name.StartsWith(target+" ",StringComparison.OrdinalIgnoreCase)).ToArray();if(matches.Length==1)entry=matches[0];}
                if(entry!=null) {Start("explorer.exe","\"shell:AppsFolder\\"+entry.AppID+"\"");return null;}
                if(!string.IsNullOrWhiteSpace(app.Fallback)){Start(Environment.ExpandEnvironmentVariables(app.Fallback));return null;}
                return $"No se encontró {app.Name} en el menú Inicio. Configura su ruta o vuelve a detectar las aplicaciones.";
            }
            if(app.Kind=="path" && !File.Exists(target) && !Directory.Exists(target))return "No existe la ruta: "+target;
            Start(target,app.Arguments); return null;
        }catch(Exception e){return e.Message;}
    }
    private static void Start(string target,string? args=null){using var p=Process.Start(new ProcessStartInfo(target){UseShellExecute=true,Arguments=args??""});}
}
