using System.Text.Json;

namespace GridDesk;

internal sealed class Section
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "新分格";
    public string Kind { get; set; } = "custom";
    public int Color { get; set; }
    public bool Folded { get; set; }
    public List<string> Paths { get; set; } = [];
    public double? X { get; set; }
    public double? Y { get; set; }
    public double W { get; set; } = 390;
    public double H { get; set; } = 310;
}

internal sealed record Appearance(int Transparency=48,int Radius=20,int FolderColor=0,string Picture="",
    string Material="Acrylic",string Theme="System",string Accent="#FF943F",string Tone="Neutral",bool Black=false,bool HoverExpand=true,bool RedrawWindows=true,bool RedrawThirdParty=true,bool GlassBorder=true)
{
    public bool Frost=>Material is "Acrylic" or "Frosted";
    public Appearance Validated()=>this with {
        Transparency=Math.Clamp(Transparency,15,85),
        Material=Material is "Acrylic" or "Frosted" or "Clear" or "Solid"?Material:"Acrylic",
        Theme=Theme is "Light" or "Dark" or "System"?Theme:"System",
        Accent=Accent is {Length:7} && Accent[0]=='#' && Accent.Skip(1).All(Uri.IsHexDigit)?Accent.ToUpperInvariant():"#FF943F",
        Tone=Tone is "Neutral" or "Cool" or "Warm" or "Accent"?Tone:"Neutral"
    };
}
internal sealed class Layout
{
    public List<Section> Groups { get; set; } = [];
    public List<string> Loose {get;set;}=[];
    public Dictionary<string,double[]> Positions {get;set;}=new();
    public List<string> Hidden { get; set; } = [];
    public Appearance Look {get;set;}=new();
    public bool Compact { get; set; }
    public bool Widgets { get; set; }
    public static readonly StringComparer Same = StringComparer.OrdinalIgnoreCase;
    public static readonly string[] Roots = new[] {
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
    }.Where(Directory.Exists).Distinct(Same).ToArray();

    static readonly (string kind, string name, int color)[] Defaults = [
        ("ai","AI 工具",0), ("art","设计创作",1), ("apps","日常应用",2),
        ("folder","文件夹",3), ("docs","桌面文件",4), ("play","影音游戏",5)
    ];
    public static string Title(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".lnk" or ".url" or ".appref-ms" && !Directory.Exists(path)
            ? AppTitles.Shorten(Path.GetFileNameWithoutExtension(path)) : Path.GetFileName(path);
    }

    public static string Classify(string path)
    {
        var type = SortRules.Category(path, Directory.Exists(path));
        if (type == "文件夹") return "folder";
        if (type != "应用") return "docs";
        var name = Path.GetFileNameWithoutExtension(path);
        bool Matches(params string[] keys) => keys.Any(k => name.Contains(k,StringComparison.OrdinalIgnoreCase));
        if (Matches("ChatGPT","Claude","Codex","Copilot","豆包","Gemini","Antigravity","千问","DeepSeek","WorkBuddy","LM Studio","Google Flow","Flova","Kimi","Cursor","Trae","Ollama")) return "ai";
        if (Matches("设计","超绘","像素蛋糕","剪映","3ds Max","Blender","D5 ","AutoCAD","Sketch","LayOut","ArtCraft","FilmCraft","Adobe","Photoshop","Figma","Upscayl","Cinema 4D","DaVinci","Illustrator","Rhino","Revit","Enscape")) return "art";
        if (Matches("Steam","音乐","游戏","短剧","加速器","Discord","OBS Studio","玩家","Epic Games","视频","哔哩","Spotify","VLC","PotPlayer")) return "play";
        return "apps";
    }

    public IEnumerable<string> All => Groups.SelectMany(g=>g.Paths);
    public static bool OnDesktop(string path) => Roots.Contains(Path.GetDirectoryName(path) ?? "",Same);
    public static IEnumerable<string> Scan()
    {
        foreach(var root in Roots)
        {
            FileSystemInfo[] entries;
            try { entries = new DirectoryInfo(root).GetFileSystemInfos(); }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) { continue; }
            foreach(var entry in entries.OrderBy(f=>f.Name,StringComparer.CurrentCultureIgnoreCase))
                if ((entry.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0 && !SortRules.IsIgnored(entry.Name))
                    yield return entry.FullName;
        }
    }

    public void Organize(IEnumerable<string> paths)
    {
        var files = paths.Except(Loose,Same).Distinct(Same).OrderBy(Title,StringComparer.CurrentCultureIgnoreCase).ToList();
        Groups = Defaults.Select(d=>new Section {Kind=d.kind,Name=d.name,Color=d.color}).ToList();
        Hidden.Clear();
        foreach (var path in files) Place(path);
    }

    void Place(string path)
    {
        var kind = Classify(path);
        var group = Groups.FirstOrDefault(g=>g.Kind==kind) ?? Groups.FirstOrDefault(g=>g.Kind=="docs") ?? Groups.First();
        group.Paths.Add(path);
    }

    public bool Sync()
    {
        if(Groups.Count==0) { Organize(Scan()); return true; }
        return Discover(Scan());
    }
    public bool Discover(IEnumerable<string> entries)
    {
        var seen = new HashSet<string>(All.Concat(Hidden).Concat(Loose),Same);
        bool changed = false;
        foreach(var path in entries)
            if(seen.Add(path)) { Loose.Add(path); changed=true; }
        return changed;
    }

    public void RenamePath(string before,string after)
    {
        if(SortRules.IsIgnored(after)) return;
        if(Positions.Remove(before,out var pos))Positions[after]=pos;
        foreach (var list in Groups.Select(g=>g.Paths).Append(Hidden).Append(Loose))
        {
            var i=list.FindIndex(p=>Same.Equals(p,before));
            if(i<0) continue;
            if(!Same.Equals(before,after) && All.Concat(Hidden).Concat(Loose).Contains(after,Same)) list.RemoveAt(i);
            else list[i]=after;
            return;
        }
    }

    public void Remove(string path,bool hide)
    {
        foreach(var g in Groups) g.Paths.RemoveAll(p=>Same.Equals(p,path));
        Loose.RemoveAll(p=>Same.Equals(p,path));
        Positions.Remove(path);
        Hidden.RemoveAll(p=>Same.Equals(p,path));
        if(hide && OnDesktop(path)) Hidden.Add(path);
    }

    public void Move(IEnumerable<string> paths,Section to,string? before=null)
    {
        foreach (var path in paths.Distinct(Same).ToArray())
        {
            if(Same.Equals(before,path)) continue;
            Remove(path,false);
            int i=to.Paths.FindIndex(p=>Same.Equals(p,before));
            if(i<0) to.Paths.Add(path); else to.Paths.Insert(i,path);
        }
        to.Folded=false;
    }
}

internal sealed class Storage(string folder)
{
    readonly string file = Path.Combine(folder,"layout.json");
    static readonly JsonSerializerOptions Options = new(){IgnoreReadOnlyProperties=true,WriteIndented=true};
    public static string Encode(Layout layout) => JsonSerializer.Serialize(layout,Options);
    public static Layout Decode(string json)
    {
        var state=JsonSerializer.Deserialize<Layout>(json,Options) ?? throw new InvalidDataException();
        if(state.Loose==null || state.Positions==null || state.Groups==null || state.Hidden==null || state.Groups.Any(g=>g==null || g.Paths==null || string.IsNullOrWhiteSpace(g.Name)
            || g.Color is <0 or >5 || g.Paths.Any(p=>!Path.IsPathFullyQualified(p))) || state.Groups.Select(g=>g.Id).Distinct().Count()!=state.Groups.Count)
            throw new InvalidDataException();
        if(state.Look==null || state.Look.Radius is <0 or >32 || state.Look.Transparency is <0 or >100 || state.Look.FolderColor is <0 or >5) state.Look=new();
        using var source=JsonDocument.Parse(json);
        // Before 1.3, Frost was the only material switch.
        if(source.RootElement.TryGetProperty("Look",out var look) && look.ValueKind==JsonValueKind.Object &&
           !look.TryGetProperty("Material",out _) && look.TryGetProperty("Frost",out var frost) && frost.ValueKind==JsonValueKind.False)
            state.Look=state.Look with{Material="Clear"};
        // Layouts saved before 1.4 default to the new hover-expand behaviour.
        if(source.RootElement.TryGetProperty("Look",out var savedLook) && savedLook.ValueKind==JsonValueKind.Object &&
           !savedLook.TryGetProperty("HoverExpand",out _))
            state.Look=state.Look with{HoverExpand=true};
        // Older layouts predate the 1px glass border switch and default it on.
        if(source.RootElement.TryGetProperty("Look",out var borderLook) && borderLook.ValueKind==JsonValueKind.Object &&
           !borderLook.TryGetProperty("GlassBorder",out _))
            state.Look=state.Look with{GlassBorder=true};
        state.Look=state.Look.Validated();
        return state;
    }
    public Layout Load()
    {
        foreach(string f in new[]{file,file+".bak"})
        {
            if(!File.Exists(f)) continue;
            try { return Decode(File.ReadAllText(f)); }
            catch(Exception e) when (e is JsonException or InvalidDataException or ArgumentException)
            {
                File.Copy(f,f+".invalid-"+DateTime.Now.Ticks);
            }
        }
        return new Layout();
    }
    public void Save(Layout value)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(file+".tmp",Encode(value));
        if(File.Exists(file)) File.Replace(file+".tmp",file,file+".bak");
        else File.Move(file+".tmp",file);
    }
}
