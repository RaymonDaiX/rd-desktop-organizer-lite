namespace GridDesk;
internal static class Preview
{
    [DllImport("gdi32.dll")]static extern nint CreateRectRgn(int l,int t,int r,int b);
    [DllImport("gdi32.dll")]static extern bool PtInRegion(nint r,int x,int y);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(nint r);
    [DllImport("user32.dll")]static extern int GetWindowRgn(nint h,nint r);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h,nint after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] static extern nint SendMessage(nint h,int msg,nint p,ref Box proposed);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint hwnd,out Box box);
    static IEnumerable<T> Find<T>(DependencyObject parent) where T:DependencyObject
    {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)
        {
            var child=VisualTreeHelper.GetChild(parent,i);
            if(child is T match)yield return match;
            foreach(var next in Find<T>(child))yield return next;
        }
    }
    static void Click(AppearanceDialog dialog,string name)
    {
        dialog.UpdateLayout();
        var button=Find<Button>(dialog).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==name);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
    }
    internal static async void Run(App app)
    {
        const string report="ui-tests.txt";
        void Check(bool ok,string text)
        {
            if(!ok) throw new Exception(text);
            File.AppendAllText(report,"PASS  "+text+Environment.NewLine);
        }
        try
        {
            File.WriteAllText(report,"");
            await System.Threading.Tasks.Task.Delay(1900);
            var board=app.Board;
            Check(app.State.Groups.Count==0 && board.BoardGrid.Children.Count==0,"first launch starts without scanning, classifying or creating sections");
            if(app.State.Groups.Count==0)
                app.Change(()=>{
                    string[] names=["工作项目","设计素材","常用工具","资料文档","临时文件","影音娱乐"];
                    for(int i=0;i<names.Length;i++) app.State.Groups.Add(new Section{Name=names[i],Color=i});
                });
            Capture(board,"preview.png");
            var samplePath=Path.GetFullPath("preview.png");
            if(!app.State.Groups[0].Paths.Contains(samplePath))
                app.Change(()=>app.State.Move([samplePath],app.State.Groups[0]));
            var original=Storage.Encode(app.State);
            Check(board.BoardGrid.Children.Count==6,"render dashboard with manually created sections");
            var path=app.State.All.FirstOrDefault()??Path.GetFullPath("example.txt");
            var group=app.State.Groups.Last(g=>!g.Paths.Contains(path));
            var card=(Card)board.BoardGrid.Children[app.State.Groups.IndexOf(group)];
            if(app.State.All.Contains(path))
            {
                card.AcceptDrop(new DataObject("GridDesk.Item.1",path),null);
                Check(group.Paths.Contains(path) && app.State.All.Count(p=>p==path)==1,"drop internal item into another group");
                app.Undo();
                Check(Storage.Encode(app.State)==original,"undo move");
            }
            card=(Card)board.BoardGrid.Children[1];
            var files=new DataObject(DataFormats.FileDrop,new[]{Path.GetFullPath("preview.png"),Path.GetFullPath("desktop.ini")});
            card.AcceptDrop(files,null);
            Check(app.State.Groups[1].Paths.Contains(Path.GetFullPath("preview.png")) && !app.State.All.Contains(Path.GetFullPath("desktop.ini")),"Explorer drop handling and metadata filter");
            app.Undo();
            var id=app.State.Groups[0].Id;
            card=(Card)board.BoardGrid.Children[1];
            card.AcceptDrop(new DataObject("GridDesk.Section.1",id),null);
            Check(app.State.Groups[1].Id==id,"drop group to reorder");
            app.Undo();
            var bg=new Window{WindowStyle=WindowStyle.None,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,
                Background=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,.6),
                    GradientStops={new GradientStop(Ui.Ink("#092352").Color,0),new GradientStop(Ui.Ink("#196AF7").Color,.4),
                    new GradientStop(Ui.Ink("#F36984").Color,.45),new GradientStop(Ui.Ink("#791E57").Color,1)}}};
            app.ShowWidgets();
            await System.Threading.Tasks.Task.Delay(480);
            var widgets=Application.Current.Windows.OfType<Widget>().ToArray();
            Check(widgets.Length==6 && widgets.All(w=>w.IsVisible && w.ActualHeight>=160),"switch to six widgets");
            var widget=widgets.Single(w=>w.Section==app.State.Groups[0]);
            GetWindowRect(new WindowInteropHelper(widget).Handle,out var prior);
            var proposed=new Box(prior.L+7,prior.T+6,prior.R+7,prior.B+6);
            SendMessage(new WindowInteropHelper(widget).Handle,0x216,0,ref proposed);
            Check(proposed==prior,$"native WM_MOVING {proposed} vs {prior}");
            Check(widget.Effects.Glass,"Windows accepts glass backdrop");
            var modes=new AppearanceDialog(app){Owner=widget};
            modes.Show();
            await System.Threading.Tasks.Task.Delay(125);
            Click(modes,"深色");Click(modes,"墨黑");Click(modes,"紫藤");Click(modes,"暖调");
            Click(modes,"毛玻璃");
            Check(modes.Value is {Black:true,Accent:"#A56AE4",Tone:"Warm",Material:"Frosted"} && Skin.IsDark && widgets.All(w=>w.Effects.Glass),"dark theme, palette, tone, frosted widgets");
            Click(modes,"纯色");
            Check(!Find<Slider>(modes).First().IsEnabled && widgets.All(w=>!w.Effects.Glass),"solid disables transparency and blur");
            Click(modes,"浅色");Click(modes,"湖蓝");Click(modes,"冷调");Click(modes,"毛玻璃");
            await System.Threading.Tasks.Task.Delay(130);
            Capture(modes,"light-frosted.png");
            Check(!Skin.IsDark && Skin.Accent.Color==Ink("#278CE8").Color,"light palette applied");
            Click(modes,"恢复默认外观");
            Check(Skin.IsDark==Skin.SystemIsDark() && modes.Value.Theme=="System","auto theme detects Windows");
            Skin.Apply(modes.Value,true);Check(Skin.IsDark,"simulated Windows dark preference");
            Skin.Apply(modes.Value,false);Check(!Skin.IsDark,"simulated Windows light preference");
            modes.Refresh();
            Click(modes,"清透面板");
            Check(!modes.Value.Frost && widgets.All(w=>!w.Effects.Glass),"click clear and update all six widgets");
            Click(modes,"清透面板");
            var sliders=Find<Slider>(modes).ToArray();
            sliders[0].Value=65;sliders[1].Value=26;
            for(int i=0;i<10;i++){Click(modes,"毛玻璃");Click(modes,"清透面板");}
            Check(!modes.Value.Frost && modes.Value.Transparency==65 && modes.Value.Radius==26,"20 mode switches preserve custom transparency and radius");
            Capture(modes,"clear-panel.png");
            Click(modes,"恢复默认外观");Click(modes,"恢复默认外观");
            Check(modes.Value==new Appearance() && widgets.All(w=>w.Effects.Glass),"reset twice restores defaults and glass");
            modes.Close();
            void EditAppearance(params string[] clicks)
            {
                Exception? error=null;
                app.Dispatcher.InvokeAsync(()=>{
                    var open=app.Windows.OfType<AppearanceDialog>().Single();
                    try{foreach(var action in clicks)Click(open,action);}
                    catch(Exception ex){error=ex;open.Close();}
                },DispatcherPriority.ApplicationIdle);
                app.Customize(widget);
                if(error!=null)throw new InvalidOperationException("modal appearance edit",error);
            }
            var defaultLook=app.State.Look;
            EditAppearance("浅色","清透面板","青碧","强调色","应用");
            Check(app.State.Look is {Theme:"Light",Tone:"Accent",Accent:"#21A4A6"} && !Skin.IsDark,"persist accent, tone and theme");
            Check(!app.State.Look.Frost && widgets.All(w=>!w.Effects.Glass),"apply clear mode from desktop dialog");
            EditAppearance("深色","亚克力","琥珀橙","取消");
            Check(!Skin.IsDark && Skin.Accent.Color==Ink("#21A4A6").Color,"cancel restores theme and accent");
            Check(!app.State.Look.Frost && widgets.All(w=>!w.Effects.Glass),"cancel restores applied clear mode");
            EditAppearance("恢复默认外观","应用");
            Check(app.State.Look==defaultLook && widgets.All(w=>w.Effects.Glass),"apply restored defaults");

            widget.Left=50;widget.Top=140;bg.Topmost=true;
            bg.Left=widget.Left-6;bg.Top=widget.Top-6;bg.Width=widget.Width+12;bg.Height=widget.Height+12;
            bg.Show();widget.Topmost=true;widget.Activate();
            bg.Width+=140;bg.Height+=80;
            await System.Threading.Tasks.Task.Delay(750);
            CaptureGlass(widget,"active.png");
            widgets.Last(w=>w!=widget).Activate();
            await System.Threading.Tasks.Task.Delay(550);
            CaptureGlass(widget,"inactive.png");
            bg.Background=Ink("#132542");
            await System.Threading.Tasks.Task.Delay(480);
            CaptureGlass(widget,"corners.png");
            var cornerHandle=new WindowInteropHelper(widget).Handle;
            var region=CreateRectRgn(0,0,1,1);
            var regionType=GetWindowRgn(cornerHandle,region);
            Check(regionType==3 && !PtInRegion(region,1,1) && PtInRegion(region,80,80),"window clips actual rounded corners");
            DeleteObject(region);
            void VerifyCorners(string file)
            {
                using var im=new System.Drawing.Bitmap(file);
                bool Correct(int x,int y)=>(im.GetPixel(x,y).ToArgb() & 0xffffff)==0x132542;
                Check(Correct(1,1)&&Correct(im.Width-2,1)&&Correct(1,im.Height-2)&&Correct(im.Width-2,im.Height-2)
                    && !Correct(20,20),"four clean corners and visible panel: "+file);
            }
            VerifyCorners("corners.png");
            var layoutGrid=Find<System.Windows.Controls.Primitives.UniformGrid>(widget).Single();
            var originalItems=layoutGrid.Children.Cast<UIElement>().ToArray();
            GetWindowRect(cornerHandle,out var box);
            int commits=0;
            for(int shift=0;shift<=92;shift+=2)
            {
                var proposal=box with{R=box.R+shift,B=box.B+shift};
                SendMessage(cornerHandle,0x214,8,ref proposal);
                GetWindowRect(cornerHandle,out var actual);
                if(proposal==actual)continue;
                commits++;
                SetWindowPos(cornerHandle,0,proposal.L,proposal.T,proposal.R-proposal.L,proposal.B-proposal.T,0x14);
                await System.Threading.Tasks.Task.Delay(95);
            }
            Check(commits==2 && layoutGrid.Columns==5 && widget.ActualHeight==390 && widget.ActualWidth==480,
                $"stepped resize from 4 x 3 to 5 x 4 in {commits} layout changes");
            Check(layoutGrid.Children.Cast<UIElement>().SequenceEqual(originalItems) && originalItems.Cast<FrameworkElement>().All(t=>t.ActualHeight==80),
                "resize keeps original icon controls and stable row height");
            bg.Height+=90;
            app.Live(app.State.Look with{Theme="Light",Transparency=85,Radius=26,Material="Frosted"});
            await System.Threading.Tasks.Task.Delay(400);
            CaptureGlass(widget,"resized.png");VerifyCorners("resized.png");
            app.Live(app.State.Look);app.EndPreview();
            SetWindowPos(cornerHandle,0,box.L,box.T,box.R-box.L,box.B-box.T,0x14);
            await System.Threading.Tasks.Task.Delay(260);
            app.Change(()=>widget.Section.Folded=true);
            await System.Threading.Tasks.Task.Delay(260);
            CaptureGlass(widget,"folded.png");VerifyCorners("folded.png");
            app.Change(()=>widget.Section.Folded=false);
            await System.Threading.Tasks.Task.Delay(180);
            widget.Topmost=false;
            var art=widgets.Single(w=>w.Section==app.State.Groups[1]);
            art.Left=50;art.Top=140;art.Topmost=true;art.Activate();
            while(art.Section.Paths.Count<13)art.Section.Paths.Add(Path.GetFullPath("sample"+art.Section.Paths.Count+".txt"));
            art.Render();
            await System.Threading.Tasks.Task.Delay(320);
            var artCard=(Card)art.Content;
            var marker=Find<System.Windows.Controls.Primitives.Thumb>(artCard).Single(t=>t.Template==app.FindResource("ScrollHint"));
            var tileGrid=Find<System.Windows.Controls.Primitives.UniformGrid>(artCard).Single();
            var firstTile=(FrameworkElement)tileGrid.Children[0];
            var initialWidth=firstTile.ActualWidth;
            Check(artCard.Scroll.ScrollableHeight>0 && marker.Opacity==0 && !marker.IsHitTestVisible,"overflow card is clean at rest");
            CaptureGlass(art,"design-idle.png");
            artCard.Scroll.ScrollToBottom();
            await System.Threading.Tasks.Task.Delay(185);
            Check(artCard.Scroll.VerticalOffset>0 && marker.Opacity>0 && ((Border)marker.Template.FindName("Pill",marker)).ActualWidth==3,"scroll reaches extra row with 3 DIP hint");
            CaptureGlass(art,"design-scroll.png");
            await System.Threading.Tasks.Task.Delay(800);
            Check(marker.Opacity==0 && !marker.IsHitTestVisible && firstTile.ActualWidth==initialWidth && tileGrid.Columns==4,"fade leaves no hit area or layout change");
            CaptureGlass(art,"design-rest.png");
            art.Topmost=false;bg.Close();
            Capture(widget,"widget.png");
            var h=widget.Height;
            app.Change(()=>widget.Section.Folded=true);
            await System.Threading.Tasks.Task.Delay(100);
            Check(widget.ActualHeight==58,"collapse widget");
            app.Change(()=>widget.Section.Folded=false);
            await System.Threading.Tasks.Task.Delay(100);
            Check(Math.Abs(widget.ActualHeight-h)<1,$"restore expanded height {h} -> {widget.ActualHeight}, setting {widget.Section.H}, target {widget.Height}");
            app.ShowBoard();
            board.Query.Text="工作";
            await System.Threading.Tasks.Task.Delay(150);
            Check(board.IsVisible && board.BoardGrid.Children.Count>=1 && !Application.Current.Windows.OfType<Widget>().Any(),"return to dashboard and search");
            board.Query.Clear();
            board.Width=790;board.Height=560;
            app.State.Compact=true;app.Draw();
            await System.Threading.Tasks.Task.Delay(240);
            Capture(board,"compact.png");
            Check(board.BoardGrid.ColumnDefinitions.Count==2,"responsive compact layout");
            var d=new SectionDialog(null,1){Owner=board};
            d.Show();
            await System.Threading.Tasks.Task.Delay(140);
            Capture(d,"dialog.png");
            d.Close();
            var a=new AppearanceDialog(app){Owner=board};
            a.Show();
            await System.Threading.Tasks.Task.Delay(220);
            Capture(a,"appearance.png");
            Click(a,"清透面板");Click(a,"亚克力");
            Check(a.Value.Frost,"dashboard mode switching");
            a.Close();
            var m=((Card)board.BoardGrid.Children[0]).Options();
            m.PlacementTarget=board;m.IsOpen=true;
            await System.Threading.Tasks.Task.Delay(200);
            CaptureVisual(m,"menu.png");m.IsOpen=false;
            var fm=Card.FileMenu(app,board,app.State.All.First(),app.State.Groups[0]);
            fm.PlacementTarget=board;fm.IsOpen=true;
            await System.Threading.Tasks.Task.Delay(180);
            CaptureVisual(fm,"file-menu.png");fm.IsOpen=false;
            var root=Directory.CreateTempSubdirectory("RdDesktop-");
            try
            {
                app.TestDesktop(root.FullName);
                var folder=Directory.CreateDirectory(Path.Combine(root.FullName,"Project")).FullName;
                var file=Path.Combine(root.FullName,"Project.txt");
                File.WriteAllText(file,"test");
                var link=Path.Combine(root.FullName,"App.lnk");File.WriteAllText(link,"test");
                await System.Threading.Tasks.Task.Delay(920);
                Check(app.State.Loose.Count==3 && app.Windows.OfType<Loose>().Count()==3,"watcher shows three new desktop icons");
                var loose=app.Windows.OfType<Loose>().Single(l=>l.FilePath==folder);
                Capture(loose,"loose.png");
                var newFile=Path.Combine(root.FullName,"New.txt");
                File.Move(file,newFile);
                await System.Threading.Tasks.Task.Delay(620);
                Check(app.State.Loose.Contains(newFile) && !app.State.Loose.Contains(file),"renaming keeps a new file ungrouped");
                var target=(Card)board.BoardGrid.Children[0];
                target.AcceptDrop(new DataObject("GridDesk.LoosePath",folder),null);
                ((Card)board.BoardGrid.Children[0]).AcceptDrop(new DataObject("GridDesk.LoosePath",link),null);
                await System.Threading.Tasks.Task.Delay(125);
                Check(app.Windows.OfType<Loose>().Count()==1 && app.State.Groups[0].Paths.Contains(folder) && Directory.Exists(folder),"dropping into group removes desktop icon only");
                app.Undo();app.Undo();await System.Threading.Tasks.Task.Delay(125);
                Check(app.Windows.OfType<Loose>().Count()==3,"undo grouping restores desktop icons");
                Check(Visuals.Picture(Path.GetFullPath("active.png"))!=null,"load local background image");
                app.Change(()=>app.State.Look=new Appearance(63,30,2,Path.GetFullPath("active.png"),"Clear"));
                await System.Threading.Tasks.Task.Delay(120);
                Check(((Card)board.BoardGrid.Children[0]).CornerRadius.TopLeft==30,"apply global radius");
                var custom=new AppearanceDialog(app){Owner=board};
                custom.Show();
                Click(custom,"毛玻璃");Click(custom,"清透面板");
                Check(custom.Value==app.State.Look,"mode changes retain image path, folder color and slider settings");
                Click(custom,"恢复默认外观");
                Check(custom.Value==new Appearance(),"reset with background image");
                custom.Close();
            }
            finally { root.Delete(true); }
            app.Quit();
        }
        catch(Exception e){File.AppendAllText(report,e.ToString());Application.Current.Shutdown(1);}
    }
    static void CaptureGlass(Widget w,string name)
    {
        var origin=w.PointToScreen(new Point(0,0));
        var edge=w.PointToScreen(new Point(w.ActualWidth,w.ActualHeight));
        using var picture=new System.Drawing.Bitmap((int)(edge.X-origin.X),(int)(edge.Y-origin.Y));
        using var graphics=System.Drawing.Graphics.FromImage(picture);
        graphics.CopyFromScreen((int)origin.X,(int)origin.Y,0,0,picture.Size);
        picture.Save(name,System.Drawing.Imaging.ImageFormat.Png);
    }
    static void Capture(Window window,string path)=>CaptureVisual(window,path);
    static void CaptureVisual(FrameworkElement window,string path)
    {
        window.UpdateLayout();
        var b=new RenderTargetBitmap((int)window.ActualWidth,(int)window.ActualHeight,96,96,PixelFormats.Pbgra32);
        b.Render(window);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(b));
        using var stream=File.Create(path);png.Save(stream);
    }
}


