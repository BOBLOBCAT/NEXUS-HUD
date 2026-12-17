using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;

namespace Nexus.Radial;
public sealed class AppItem
{
    public string Name { get; set; } = "Aplicación";
    public string Kind { get; set; } = "start";
    public string Target { get; set; } = "";
    public string? Fallback { get; set; }
    public string? Arguments { get; set; }
}
public sealed class Category
{
    public string Name { get; set; } = "Nueva";
    public string Icon { get; set; } = "ai";
    public string Color { get; set; } = "#55DDF8";
    public List<AppItem> Apps { get; set; } = new();
}
public sealed class Config
{
    public string Mode { get; set; } = "corner";
    public string Theme { get; set; } = "prism";
    public double Scale { get; set; } = 1;
    public double OrbOpacity { get; set; } = .84;
    public double Dim { get; set; } = .12;
    public int AnimationMs { get; set; } = 280;
    public bool Hotkey { get; set; } = true;
    public List<Category> Categories { get; set; } = new();
    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NexusRadial");
    public static string FilePath => Path.Combine(Folder,"config.json");
    static readonly JsonSerializerOptions Options = new(){ PropertyNamingPolicy=JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive=true, WriteIndented=true, DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingNull };
    public static Config Parse(string json)
    {
        var cfg = JsonSerializer.Deserialize<Config>(json, Options) ?? throw new InvalidDataException("Configuración vacía.");
        if (cfg.Categories == null || cfg.Categories.Count is < 1 or > 8) throw new InvalidDataException("Se permiten de 1 a 8 categorías.");
        foreach(var c in cfg.Categories)
        {
            if (c == null || string.IsNullOrWhiteSpace(c.Name) || c.Apps == null || c.Apps.Count is < 1 or > 8) throw new InvalidDataException("Cada categoría necesita nombre y de 1 a 8 aplicaciones.");
            _ = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(c.Color);
            foreach(var a in c.Apps)
                if (a == null || string.IsNullOrWhiteSpace(a.Name) || string.IsNullOrWhiteSpace(a.Target) || a.Kind is not ("start" or "url" or "path" or "exe")) throw new InvalidDataException("Aplicación inválida: nombre, target y kind (start, url, path, exe) obligatorios.");
        }
        cfg.Mode=cfg.Mode=="center"?"center":"corner";
        cfg.Theme=cfg.Theme is "prism" or "cyan" or "ember" ? cfg.Theme : "prism";
        cfg.Scale=Math.Clamp(cfg.Scale,.65,1.3); cfg.OrbOpacity=Math.Clamp(cfg.OrbOpacity,.25,1); cfg.Dim=Math.Clamp(cfg.Dim,0,.65); cfg.AnimationMs=Math.Clamp(cfg.AnimationMs,100,650);
        return cfg;
    }
    public static Config Defaults()=>Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"config.default.json")));
    public static Config Load(){ Directory.CreateDirectory(Folder); if(!File.Exists(FilePath)){ var c=Defaults(); c.Save(); return c;} return Parse(File.ReadAllText(FilePath)); }
    public string Serialize()=>JsonSerializer.Serialize(this,Options);
    public void Save(){ Directory.CreateDirectory(Folder); var tmp=FilePath+".tmp"; File.WriteAllText(tmp,Serialize()); File.Move(tmp,FilePath,true); }
}
