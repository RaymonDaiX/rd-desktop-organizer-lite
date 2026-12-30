using System.Threading;
using Forms=System.Windows.Forms;
using System.Diagnostics;

namespace GridDesk;
public partial class App : Application
{
    internal Layout State = new();
    internal Dashboard Board=null!;
    Storage store=null!;
    DesktopIcons? desktop;
    readonly DispatcherTimer desktopTimer=new(){Interval=TimeSpan.FromSeconds(2)};
    bool hideIcons;
    string hideMarker="";
    void ApplyVisibility(bool restore=false)
    {
        if(desktop==null)return;
        try
        {
            if(restore || !hideIcons)desktop.Restore();
            else if(!desktop.Hide())Board.Status("正在等待 Windows 桌面");
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException)
        {Board.Status("无法保存桌面图标状态");}
    }
    Forms.NotifyIcon? tray;
    System.Drawing.Icon? appIcon;
    Mutex? mutex;
    EventWaitHandle? activate;
    RegisteredWaitHandle? listener;
    readonly List<FileSystemWatcher> watchers=[];
    readonly List<Widget> widgets=[];
    readonly List<string> history=[];
    readonly HashSet<string> pending=new(Layout.Same);
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(400)};
    internal bool CanUndo=>history.Count>0;
    internal bool IsPreview=false;
    internal string? Warning;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        #if DEBUG
        IsPreview=e.Args.Contains("--preview");
        #endif
        if(!IsPreview)
        {
            mutex=new Mutex(true,AppIdentity.MutexName,out bool first);
            activate=new EventWaitHandle(false,EventResetMode.AutoReset,AppIdentity.ActivateEventName);
            if(!first) { if(!e.Args.Contains("--startup"))activate.Set();Shutdown();return; }
            listener=ThreadPool.RegisterWaitForSingleObject(activate,(_,_)=>Dispatcher.BeginInvoke(new Action(ShowBoard)),null,-1,false);
        }
        try
        {
            string folder=IsPreview ? Path.Combine(Path.GetTempPath(),AppIdentity.PreviewFolderPrefix+Environment.ProcessId)
              : AppIdentity.DataFolder();
            store=new Storage(folder);
            State=store.Load();
            // 启动只读取已保存布局并清理失效引用；不扫描桌面、不分类、不重建分格。
            if(!IsPreview && RemoveMissing()) Save();
            ShellIcons.Start(Dispatcher);
            Skin.Apply(State.Look);
            Board=new Dashboard(this);
            MainWindow=Board;
            #if DEBUG
            if(IsPreview){ Board.Show();Preview.Run(this);return; }
            #endif
            Directory.CreateDirectory(folder);
            desktop=new DesktopIcons(folder);
            hideMarker=Path.Combine(folder,"hide-original-icons");
            // 默认不隐藏原桌面图标，仅在用户主动开启后生效。
            hideIcons=File.Exists(hideMarker);
            if(e.Args.Contains("--enable-startup"))GridDesk.Startup.Enabled=true;
            SetupTray();
            Watch();
            if(State.Groups.Count>0 && (State.Widgets || e.Args.Contains("--startup") || e.Args.Contains("--enable-startup"))) ShowWidgets(); else Board.Show();
            ApplyVisibility();SyncLoose();
            desktopTimer.Tick+=(_,_)=>{
                if(hideIcons)ApplyVisibility();
                var look=previewLook??State.Look;
                if(look.Theme=="System" && Skin.IsDark!=Skin.SystemIsDark())
                {
                    if(Windows.OfType<AppearanceDialog>().FirstOrDefault() is { } d)d.Refresh();
                    else Draw();
                }
            };
            desktopTimer.Start();
            SessionEnding+=(_,_)=>{desktopTimer.Stop();ApplyVisibility(true);};
            AppDomain.CurrentDomain.UnhandledException+=(_,fault)=>{
                try
                {
                    File.WriteAllText(Path.Combine(folder,"last-crash.log"),
                        $"{DateTimeOffset.Now:O}  {AppIdentity.ProductName} {typeof(App).Assembly.GetName().Version}\n{fault.ExceptionObject}");
                }
                catch(Exception){ /* Do not block desktop recovery if the log cannot be written. */ }
                ApplyVisibility(true);
            };
        }
        catch(Exception ex) { MessageBox.Show(AppIdentity.ProductName+"启动失败\n"+ex.Message);Shutdown(1); }
    }
    void SetupTray()
    {
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("打开分格管理",null,(_,_)=>ShowBoard());
        menu.Items.Add("显示桌面分格",null,(_,_)=>ShowWidgets());
        menu.Items.Add("重排桌面小窗",null,(_,_)=>ResetPositions());
        menu.Items.Add("刷新桌面",null,(_,_)=>Refresh());
        menu.Items.Add("新建桌面文件夹",null,(_,_)=>NewFolder(widgets.FirstOrDefault() as Window??Board,null));
        menu.Items.Add("全局外观",null,(_,_)=>Customize(widgets.FirstOrDefault() as Window??Board));
        menu.Items.Add(new Forms.ToolStripSeparator());
        var auto=new Forms.ToolStripMenuItem("登录 Windows 时自启动"){Checked=GridDesk.Startup.Enabled};
        auto.Click+=(_,_)=>{
            try { GridDesk.Startup.Enabled=!GridDesk.Startup.Enabled; auto.Checked=GridDesk.Startup.Enabled; }
            catch(Exception e){ MessageBox.Show(e.Message,"无法更改自启动"); }
        };
        menu.Items.Add(auto);
        var icons=new Forms.ToolStripMenuItem("桌面仅显示未归类项目"){Checked=hideIcons};
        icons.Click+=(_,_)=>{
            try
            {
                bool next=!hideIcons;
                if(next)
                {
                    if(State.DiscoverDesktop()) Save();
                    File.WriteAllText(hideMarker,"1");
                }
                else
                {
                    if(File.Exists(hideMarker)) File.Delete(hideMarker);
                }
                hideIcons=next;
                icons.Checked=hideIcons;
                ApplyVisibility();Draw();
            }
            catch(Exception e){MessageBox.Show(e.Message,"无法更改图标设置");}
        };
        menu.Items.Add(icons);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出 Rd桌面整理",null,(_,_)=>Quit());
        using var stream=GetResourceStream(new Uri("pack://application:,,,/GridDesk.ico")).Stream;
        appIcon=new System.Drawing.Icon(stream,32,32);
        tray=new Forms.NotifyIcon{Text=AppIdentity.ProductName+" · 双击打开管理窗口",Icon=appIcon,Visible=true,ContextMenuStrip=menu};
        tray.DoubleClick+=(_,_)=>ShowBoard();
    }
    internal void Watch()
    {
        timer.Tick+=(_,_)=>{
            timer.Stop();
            var entries=pending.ToArray();
            pending.Clear();
            if(State.Discover(entries.Where(Path.Exists))){ Save();Draw(); }
        };
        foreach(var path in Layout.Roots.Distinct(Layout.Same))
        {
            try
            {
                var w=new FileSystemWatcher(path){NotifyFilter=NotifyFilters.FileName|NotifyFilters.DirectoryName,InternalBufferSize=32768};
                void Queue(string file)
                {
                    if(SortRules.IsIgnored(file))return;
                    pending.Add(file);timer.Stop();timer.Start();
                }
                w.Created+=(_,e)=>Dispatcher.BeginInvoke(new Action(()=>{if(Path.Exists(e.FullPath))Queue(e.FullPath);}));
                w.Error+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{Warning="部分桌面目录无法监控，请手动刷新";Board?.Status(Warning);}));
                w.Deleted+=(_,e)=>Dispatcher.BeginInvoke(new Action(()=>{
                    pending.Remove(e.FullPath);
                    if(!Path.Exists(e.FullPath)) { State.Remove(e.FullPath,false);Save();Draw(); }
                }));
                w.Renamed+=(_,e)=>Dispatcher.BeginInvoke(new Action(()=>{
                    pending.Remove(e.OldFullPath);
                    State.RenamePath(e.OldFullPath,e.FullPath);
                    if(Path.Exists(e.FullPath) && !SortRules.IsIgnored(e.FullPath)) State.Discover([e.FullPath]);
                    Save();Draw();
                }));
                w.EnableRaisingEvents=true;
                watchers.Add(w);
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){ Warning="部分桌面目录无法监控，请手动刷新"; }
        }
    }
    internal void Save()
    {
        try { store.Save(State); }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        { Warning="布局保存失败，请检查写入权限";Board?.Status(Warning); }
    }
    internal void Change(Action edit,string message="布局已保存")
    {
        string before=Storage.Encode(State);
        edit();
        if(before!=Storage.Encode(State))
        {
            history.Add(before); if(history.Count>30) history.RemoveAt(0);
            Save();
        }
        Draw();Board.Status(Warning??message);
    }
    internal void Undo()
    {
        if(!CanUndo) return;
        bool widgetsMode=State.Widgets;
        State=Storage.Decode(history[^1]);history.RemoveAt(history.Count-1);
        State.Widgets=widgetsMode;
        RemoveMissing();
        Save();Draw();Board.Status("已撤销上一步");
    }
    bool RemoveMissing()
    {
        bool changed=false;
        foreach(var path in State.All.Concat(State.Hidden).Concat(State.Loose).Where(Layout.OnDesktop).ToList())
            if(!Path.Exists(path)) { State.Remove(path,false);changed=true; }
        return changed;
    }
    internal void Refresh()
    {
        ShellIcons.Clear();
        bool changed=RemoveMissing();
        // 用户主动刷新：只更新未归类桌面项目，不自动分类或分格。
        if(State.DiscoverDesktop()) changed=true;
        if(changed) Save();
        Draw();Board.Status("已刷新桌面");
    }
    internal void Draw()
    {
        Skin.Apply(previewLook??State.Look);
        Board.Render();
        if(!State.Widgets){SyncLoose();return;}
        foreach(var w in widgets.ToArray())
        {
            if(!State.Groups.Contains(w.Section)) {w.Dismiss();widgets.Remove(w);}
            else w.Render();
        }
        foreach(var g in State.Groups.Where(g=>!widgets.Any(w=>w.Section==g)))
        {
            var w=new Widget(this,g,State.Groups.IndexOf(g));
            if(g.X==null && widgets.Any(existing=>Math.Abs(w.Left-existing.Left)<30 && Math.Abs(w.Top-existing.Top)<30))
            {
                double offset=24*(widgets.Count%7);
                w.Left=SystemParameters.WorkArea.Left+50+offset;
                w.Top=SystemParameters.WorkArea.Top+50+offset;
            }
            widgets.Add(w);w.Show();
        }
        SyncLoose();
    }
    internal void ShowBoard()
    {
        if(Board==null) return;
        foreach(var w in widgets) w.Dismiss();
        widgets.Clear();
        State.Widgets=false;
        Board.Show();
        if(Board.WindowState==WindowState.Minimized) Board.WindowState=WindowState.Normal;
        Board.Activate(); Save(); Board.Render();SyncLoose();
    }
    void ResetPositions()
    {
        foreach(var w in widgets) w.Dismiss();
        widgets.Clear();
        Change(()=>{foreach(var g in State.Groups){g.X=null;g.Y=null;}});
        ShowWidgets();
    }
    internal void ShowWidgets()
    {
        if(State.Groups.Count==0){ShowBoard();return;}
        State.Widgets=true;Board.Hide();Draw();Save();
        foreach(var w in widgets) {w.WindowState=WindowState.Normal;w.Activate();}
    }
    internal void Quit()
    {
        Save();
        foreach(var l in looseWindows.Values)l.Close();
        foreach(var w in widgets) w.Dismiss();
        widgets.Clear();Shutdown();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        desktopTimer.Stop();ApplyVisibility(true);
        foreach(var w in watchers) w.Dispose();
        if(tray!=null){tray.Visible=false;tray.Dispose();}
        appIcon?.Dispose();listener?.Unregister(null);activate?.Dispose();mutex?.Dispose();
        base.OnExit(e);
    }

    internal void Edit(Window owner,Section? g=null)
    {
        var dialog=new SectionDialog(g,State.Groups.Count%6){Owner=owner};
        if(dialog.ShowDialog()!=true) return;
        Change(()=>{
            if(g==null){g=new Section();State.Groups.Insert(0,g);}
            g.Name=dialog.Value;g.Color=dialog.ColorIndex;
        });
        if(!State.Widgets) Board.ToTop();
    }
    internal void Delete(Window owner,Section g)
    {
        if(State.Groups.Count<=1) return;
        var dest=State.Groups.First(x=>x!=g);
        if(g.Paths.Count!=0 && MessageBox.Show(owner,$"移除「{g.Name}」并将其中的 {g.Paths.Count} 个项目放入「{dest.Name}」？\n原文件保持不变。","移除分格",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK) return;
        Change(()=>{dest.Paths.AddRange(g.Paths);State.Groups.Remove(g);});
    }
    internal static void Launch(string path,bool reveal=false)
    {
        try
        {
            if(!Path.Exists(path)) throw new FileNotFoundException("项目已移动或删除，请刷新桌面或移除此引用。");
            var psi=reveal?new ProcessStartInfo("explorer.exe","/select,\""+path+"\""):new ProcessStartInfo(path);
            psi.UseShellExecute=true;
            Process.Start(psi);
        }
        catch(Exception e){MessageBox.Show(e.Message,"无法打开项目");}
    }
}
