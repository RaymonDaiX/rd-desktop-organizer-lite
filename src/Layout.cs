using System.Text.Json;

namespace GridDesk;

internal sealed class Section
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "新分格";
    public int Color { get; set; }
    public bool Folded { get; set; }
    public List<string> Paths { get; set; } = [];
    public double? X { get; set; }
    public double? Y { get; set; }
    public double W { get; set; } = 390;
    public double H { get; set; } = 310;
}

internal sealed record Appearance(int Transparency=44,int Radius=18,int FolderColor=0,string Picture="",
    string Material="Acrylic",string Theme="System",string Accent="#FF943F",string Tone="Neutral",bool Black=false)
{
    public bool Frost=>Material is "Acrylic" or "Frosted";
    public Appearance Validated()=>this with {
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

    public static string Title(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".lnk" or ".url" or ".appref-ms" && !Directory.Exists(path)
            ? AppTitles.Shorten(Path.GetFileNameWithoutExtension(path)) : Path.GetFileName(path);
    }

    public IEnumerable<string> All => Groups.SelectMany(g=>g.Paths);
    public static bool OnDesktop(string path) => Roots.Contains(Path.GetDirectoryName(path) ?? "",Same);

    // 仅在用户主动刷新或开启桌面显示时调用；只发现未归类项目，不分类也不创建分格。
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

    public bool DiscoverDesktop() => Discover(Scan());

    public bool Discover(IEnumerable<string> entries)
    {
        var seen = new HashSet<string>(All.Concat(Hidden).Concat(Loose),Same);
        bool changed = false;
        foreach(var path in entries)
            if(!string.IsNullOrWhiteSpace(path) && seen.Add(path)) { Loose.Add(path); changed=true; }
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
        if(state.Look==null || state.Look.Radius is <0 or >32 || state.Look.Transparency is <0 or >85 || state.Look.FolderColor is <0 or >5) state.Look=new();
        using var source=JsonDocument.Parse(json);
        // Before 1.3, Frost was the only material switch.
        if(source.RootElement.TryGetProperty("Look",out var look) && look.ValueKind==JsonValueKind.Object &&
           !look.TryGetProperty("Material",out _) && look.TryGetProperty("Frost",out var frost) && frost.ValueKind==JsonValueKind.False)
            state.Look=state.Look with{Material="Clear"};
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
