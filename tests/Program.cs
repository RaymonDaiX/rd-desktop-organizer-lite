using System.Reflection;
using GridDesk;
int count=0;
void Check(bool ok,string name)
{
    if(!ok) throw new Exception(name);
    Console.WriteLine($"PASS  {++count}  {name}");
}
Check(Layout.Title(@"D:\AutoCAD 2026 - 简体中文 (Simplified Chinese).lnk")=="AutoCad" && Layout.Title(@"D:\AutoCAD LT.lnk")=="AutoCAD LT","short product names, preserve variants");
Check(Layout.Title(@"D:\3ds Max 2027.lnk")=="3ds Max" && Layout.Title(@"D:\Blender 5.3.lnk")=="Blender","preserve meaningful digits");
Check(AppIdentity.DataFolderName=="GridDeskOpen" && Path.GetFileName(AppIdentity.DataFolder())==AppIdentity.DataFolderName && AppIdentity.DataFolderName!="GridDesk","isolated data folder");
Check(AppIdentity.MutexName.Contains("GridDeskOpen") && AppIdentity.StartupValueName=="GridDeskOpen","isolated mutex and startup entry");
Check(AppIdentity.Author=="RaymonDaiX" && AppIdentity.Email=="Raymondaix@outlook.com" && AppIdentity.License=="MIT" && AppIdentity.Copyright=="Copyright (c) 2026 RaymonDaiX","author, email and license metadata");
var repoRoot=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"..","..","..",".."));
var licensePath=Path.Combine(repoRoot,"LICENSE");
var licenseText=File.Exists(licensePath)?File.ReadAllText(licensePath):"";
Check(licenseText.Contains("MIT License") && licenseText.Contains("Copyright (c) 2026 RaymonDaiX"),"MIT license file");
var productText=File.ReadAllText(Path.Combine(repoRoot,"src","GridDesk.csproj"))+File.ReadAllText(Path.Combine(repoRoot,"src","Dashboard.xaml"));
Check(productText.Contains("RaymonDaiX") && productText.Contains("Raymondaix@outlook.com") && !productText.Contains("（Raymondaix）") && !productText.Contains("· Raymondaix"),"product display uses RaymonDaiX with unchanged email");
Check(typeof(Layout).GetMethod("Organize",BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)==null
    && typeof(Layout).GetMethod("Classify",BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)==null
    && typeof(Layout).GetMethod("Sync",BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)==null,"no auto organize, classify or sync API");
Check(typeof(SortRules).GetMethod("Category")==null && typeof(Section).GetProperty("Kind")==null,"no auto category rules or section kinds");
var root=Directory.CreateTempSubdirectory("GridDesk-tests-");
try
{
    Box work=new(0,0,1920,1080);
    Box original=new(500,400,890,710);
    Box Resize(Box p,int edge,bool compact=false,bool folded=false)=>GridSteps.Resize(p,original,edge,1,compact,folded,work);
    Check(Resize(original with{R=935},2)==original,"stay at 4 columns inside the threshold");
    var wider=Resize(original with{R=950},2);
    Check(wider==original with{R=980},"resize by one 90-unit column");
    Check(GridSteps.Resize(original with{R=931},wider,2,1,false,false,work)==wider,"prevent jitter at the same boundary");
    Check(Resize(original with{B=765},6)==original with{B=790},"resize by one 80-unit row");
    Check(Resize(new(411,321,890,710),4)==new Box(410,320,890,710),"top left resizing anchors bottom right");
    Check(Resize(new(500,400,986,790),8)==new Box(500,400,980,790),"diagonal changes both axes");
    Check(Resize(original with{B=780},6,false,true)==original,"folded height unchanged");
    Check(Resize(original with{R=1020,B=750},8,true)==original with{R=1070,B=750},"list steps use list metrics");
    Check(GridSteps.Resize(new(-1920,0,-1198,588),new(-1920,0,-1335,465),8,1.5,false,false,new(-1920,0,0,1080))==new Box(-1920,0,-1200,585),"scaled negative monitor");
    Box peer=new(200,100,500,300);
    Box Snap(Box b)=>Magnet.Snap(b,work,[peer],16,18);
    Check(Snap(new(510,109,810,309))==new Box(516,100,816,300),"right neighbor and top edge");
    Check(Snap(new(202,310,482,480))==new Box(200,316,480,486),"below and left alignment");
    Check(Snap(new(504,800,804,950))==new Box(504,800,804,950),"ignore distant peers");
    Check(Snap(new(8,0,308,200))==new Box(16,16,316,216),"screen corner");
    Check(Snap(new(1603,855,1903,1055))==new Box(1604,864,1904,1064),"bottom right work area");
    Check(Magnet.Snap(new(-1917,10,-1517,310),new(-1920,0,0,1080),[],16,18)==new Box(-1904,16,-1504,316),"negative monitor coordinates");
    Check(Snap(new(291,324,491,494))==new Box(300,316,500,486),"right edge with different sizes");

    var freshDir=root.CreateSubdirectory("fresh").FullName;
    Check(new Storage(freshDir).Load().Groups.Count==0,"first launch loads empty layout without scanning or creating sections");

    string[] paths=new[]{"ChatGpt.LNK","Blender 5.3.lnk","Example.url","foo.ZIP","Steam.lnk","draft.psd","notes.docx","clip.PrProj","README"}
        .Select(n=>Path.Combine(root.FullName,n)).ToArray();
    foreach(var f in paths) File.WriteAllText(f,"content");
    var folder=root.CreateSubdirectory("project.ZIP").FullName;
    Check(Layout.Title(paths[0])=="ChatGpt" && Layout.Title(folder)=="project.ZIP","shortcut title and directory title");
    Check(SortRules.IsIgnored("DESKTOP.ini") && SortRules.IsIgnored("Thumbs.db") && SortRules.IsIgnored("~$book.xlsx") && !SortRules.IsIgnored("notes.md"),"metadata filter");
    var discovered=new Layout();
    discovered.Discover(paths.Append(folder));
    Check(discovered.Groups.Count==0 && discovered.Loose.Count==10,"discovered desktop entries stay loose without classification or sections");

    var l=new Layout();
    var g=new Section{Name="工作",Color=0};
    var other=new Section{Name="素材",Color=3};
    l.Groups.Add(g);l.Groups.Add(other);
    l.Move(paths.Take(3),g);
    l.Move([paths[3],paths[5]],g,paths[0]);
    Check(g.Paths.SequenceEqual([paths[3],paths[5],paths[0],paths[1],paths[2]]) && l.All.Count()==5,"manual batch move before target");
    l.Move([paths[0]],g,paths[3]);
    Check(g.Paths[0]==paths[0],"manual reorder");
    l.RenamePath(paths[0],paths[0]+".bak");
    Check(g.Paths[0].EndsWith(".bak"),"rename preserves position");
    l.Remove(paths[3],true);
    Check(!l.All.Contains(paths[3]) && paths.All(f=>File.ReadAllText(f)=="content"),"references only, no changes on disk");
    var desktop=Path.Combine(Layout.Roots.First(),"test-grid-123.lnk");
    l.Move([desktop],g);l.Remove(desktop,true);
    Check(l.Hidden.Contains(desktop),"hide desktop entry");
    l.Move([desktop],g);
    Check(!l.Hidden.Contains(desktop),"re-add desktop entry");
    l.Move([desktop],g);l.Remove(desktop,true);
    var store=new Storage(root.FullName);
    g.Name="工作区";g.Color=5;g.Folded=true;g.X=-120;g.Y=30;g.W=620;g.H=542;
    l.Compact=true;l.Widgets=true;store.Save(l);
    Check(Storage.Encode(store.Load())==Storage.Encode(l),"round trip manual layout and window bounds");
    var snapshot=Storage.Encode(l);g.Name="Changed";store.Save(l);
    File.WriteAllText(Path.Combine(root.FullName,"layout.json"),"{");
    Check(Storage.Encode(store.Load())==snapshot,"restore from backup after invalid layout");
    Check(Storage.Decode("{\"Look\":{\"Frost\":false,\"Transparency\":73}}").Look is {Material:"Clear",Transparency:73},"migrate 1.2 clear mode");
    var testFolder=DesktopFiles.Create(root.FullName,"新建文件夹");
    bool collision=false;try{DesktopFiles.Create(root.FullName,"新建文件夹");}catch(IOException){collision=true;}
    Check(collision,"do not merge folders");
    var manual=new Layout();
    manual.Discover([testFolder,paths[1],paths[6]]);
    Check(manual.Loose.Count==3 && manual.Groups.Count==0 && !manual.All.Any(),"new folders, documents and shortcuts stay on desktop ungrouped");
    var rename=DesktopFiles.Rename(testFolder,"改名测试");
    manual.RenamePath(testFolder,rename);
    var section=new Section{Name="手动分格",Color=2};
    manual.Groups.Add(section);
    manual.Move([rename],section);
    manual.Look=new Appearance(68,31,3,"image.png","Clear","Dark","#FAA826","Cool",true);
    var copy=Storage.Decode(Storage.Encode(manual));
    Check(copy.Look==manual.Look && copy.Loose.Count==2 && copy.Groups.Single().Paths.Single()==rename && Directory.Exists(rename),"appearance, manual grouping and desktop items survive restart");
    Check(DesktopFiles.Recycle(rename,0) && !Directory.Exists(rename),"recycle synthetic test directory");
    var tempFile=Path.Combine(root.FullName,"Rd-test-"+Guid.NewGuid().ToString("N")+".txt");
    File.WriteAllText(tempFile,"Rd smoke test");
    Check(DesktopFiles.Recycle(tempFile,0) && !File.Exists(tempFile),"recycle synthetic test file");
    Console.WriteLine($"{count} checks passed.");
}
finally { root.Delete(true); }
